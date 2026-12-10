using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using eKafic.Model.Configuration;
using eKafic.Model.Constants;
using eKafic.Model.Messages;
using eKafic.Services.Interfaces;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace eKafic.API.Infrastructure;

/// <summary>
/// Šalje poruke na RabbitMQ red koji sluša eKafic.Worker. Servisi poruku samo stave u interni red
/// (HTTP zahtjev ne čeka RabbitMQ), a ovaj pozadinski servis je objavljuje preko jedne trajne konekcije.
/// Ako RabbitMQ nije dostupan (npr. tek se pokreće ili je restartovan), slanje se ponavlja sa
/// eksponencijalnim čekanjem (1 s, 2 s, 4 s, 8 s ... najviše 30 s), pa se poruke ne gube dok API radi.
/// </summary>
public sealed class RabbitMqPublisher : BackgroundService, IMessagePublisher
{
    private const int KapacitetReda = 1000;
    private static readonly TimeSpan PrvaPauza = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxPauza = TimeSpan.FromSeconds(30);

    private readonly ConnectionFactory _factory;
    private readonly ILogger<RabbitMqPublisher> _logger;
    private readonly Channel<EmailMessage> _red =
        Channel.CreateBounded<EmailMessage>(new BoundedChannelOptions(KapacitetReda) { SingleReader = true });
    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMqPublisher(ILogger<RabbitMqPublisher> logger)
    {
        _logger = logger;
        _factory = new ConnectionFactory
        {
            HostName = ConfigKeys.Required(ConfigKeys.RabbitHost),
            Port = int.Parse(ConfigKeys.Required(ConfigKeys.RabbitPort)),
            UserName = ConfigKeys.Required(ConfigKeys.RabbitUser),
            Password = ConfigKeys.Required(ConfigKeys.RabbitPassword),
            AutomaticRecoveryEnabled = true
        };
    }

    /// <summary>Stavlja e-mail u red za slanje; objavljivanje na RabbitMQ radi pozadinski servis.</summary>
    public async Task PublishEmailAsync(EmailMessage message, CancellationToken ct = default) =>
        await _red.Writer.WriteAsync(message, ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var poruka in _red.Reader.ReadAllAsync(stoppingToken))
            {
                await ObjaviSaPonavljanjemAsync(poruka, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            if (_red.Reader.Count > 0)
            {
                _logger.LogWarning("API se zaustavlja; {Broj} e-mail poruka nije objavljeno na RabbitMQ.", _red.Reader.Count);
            }
        }
    }

    private async Task ObjaviSaPonavljanjemAsync(EmailMessage poruka, CancellationToken ct)
    {
        var pauza = PrvaPauza;
        for (var pokusaj = 1; ; pokusaj++)
        {
            try
            {
                Objavi(poruka);
                if (pokusaj > 1)
                {
                    _logger.LogInformation("E-mail ({To}, {Subject}) je objavljen nakon {Pokusaj}. pokušaja.", poruka.To, poruka.Subject, pokusaj);
                }
                return;
            }
            catch (Exception ex) when (ex is BrokerUnreachableException or AlreadyClosedException or OperationInterruptedException or IOException)
            {
                _logger.LogWarning("RabbitMQ nije dostupan ({Razlog}); e-mail ({To}, {Subject}) se ponovo šalje za {Sekunde} s (pokušaj {Pokusaj}).",
                    ex.Message, poruka.To, poruka.Subject, pauza.TotalSeconds, pokusaj);
                ZatvoriKonekciju();
                await Task.Delay(pauza, ct);
                pauza = TimeSpan.FromSeconds(Math.Min(pauza.TotalSeconds * 2, MaxPauza.TotalSeconds));
            }
            catch (Exception ex)
            {
                // Greška koja se ponavljanjem ne bi riješila: poruka se odbacuje, a servis nastavlja sa sljedećom.
                _logger.LogError(ex, "E-mail ({To}, {Subject}) nije moguće objaviti na RabbitMQ i odbacuje se.", poruka.To, poruka.Subject);
                return;
            }
        }
    }

    private void Objavi(EmailMessage poruka)
    {
        var channel = GetChannel();
        var props = channel.CreateBasicProperties();
        props.Persistent = true;
        props.ContentType = "application/json";

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(poruka));
        channel.BasicPublish(exchange: string.Empty, routingKey: QueueNames.Email, basicProperties: props, body: body);
        _logger.LogInformation("E-mail poruka poslana na red {Queue} (primalac: {To}, naslov: {Subject}).", QueueNames.Email, poruka.To, poruka.Subject);
    }

    private IModel GetChannel()
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        _channel?.Dispose();
        if (_connection is not { IsOpen: true })
        {
            _connection?.Dispose();
            _connection = _factory.CreateConnection("ekafic-api");
        }

        _channel = _connection.CreateModel();
        _channel.QueueDeclare(queue: QueueNames.Email, durable: true, exclusive: false, autoDelete: false, arguments: null);
        return _channel;
    }

    /// <summary>Prekinuta konekcija se zatvara, kako bi sljedeći pokušaj otvorio novu.</summary>
    private void ZatvoriKonekciju()
    {
        try
        {
            _channel?.Dispose();
            _connection?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Zatvaranje prekinute RabbitMQ konekcije nije uspjelo.");
        }
        finally
        {
            _channel = null;
            _connection = null;
        }
    }

    public override void Dispose()
    {
        ZatvoriKonekciju();
        base.Dispose();
    }
}
