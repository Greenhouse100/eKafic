using System.Text;
using System.Text.Json;
using eKafic.Model.Configuration;
using eKafic.Model.Constants;
using eKafic.Model.Messages;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace eKafic.Worker;

/// <summary>
/// Sluša RabbitMQ red sa e-mail porukama (koje šalje eKafic.API) i šalje ih putem SMTP-a.
/// Neuspjelo slanje se ponavlja sa eksponencijalnim čekanjem (1 s, 2 s, 4 s, 8 s); ako ni tada
/// ne uspije, poruka se odbacuje uz logiranje razloga.
/// </summary>
public sealed class EmailConsumer : BackgroundService
{
    private static readonly TimeSpan[] PauzePonavljanja =
    {
        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(8)
    };

    private static readonly TimeSpan MaxPauzaKonekcije = TimeSpan.FromSeconds(30);

    private readonly SmtpEmailSender _sender;
    private readonly ILogger<EmailConsumer> _logger;
    private readonly ConnectionFactory _factory;
    private IConnection? _connection;
    private IModel? _channel;

    public EmailConsumer(SmtpEmailSender sender, ILogger<EmailConsumer> logger)
    {
        _sender = sender;
        _logger = logger;
        _factory = new ConnectionFactory
        {
            HostName = ConfigKeys.Required(ConfigKeys.RabbitHost),
            Port = int.Parse(ConfigKeys.Required(ConfigKeys.RabbitPort)),
            UserName = ConfigKeys.Required(ConfigKeys.RabbitUser),
            Password = ConfigKeys.Required(ConfigKeys.RabbitPassword),
            DispatchConsumersAsync = true,
            AutomaticRecoveryEnabled = true
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // RabbitMQ u Dockeru se pokreće sporije od workera: konekcija se pokušava uz eksponencijalno čekanje.
        var pauza = TimeSpan.FromSeconds(1);
        while (!stoppingToken.IsCancellationRequested && _channel == null)
        {
            try
            {
                _connection = _factory.CreateConnection("ekafic-worker");
                _channel = _connection.CreateModel();
            }
            catch (Exception ex)
            {
                _logger.LogWarning("RabbitMQ još nije dostupan ({Poruka}); novi pokušaj za {Sekunde} s.", ex.Message, pauza.TotalSeconds);
                await Task.Delay(pauza, stoppingToken);
                pauza = TimeSpan.FromSeconds(Math.Min(pauza.TotalSeconds * 2, MaxPauzaKonekcije.TotalSeconds));
            }
        }

        if (_channel == null)
        {
            return;
        }

        PratiStanjeVeze(_connection!, _channel, stoppingToken);
        _channel.QueueDeclare(queue: QueueNames.Email, durable: true, exclusive: false, autoDelete: false, arguments: null);
        _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, args) => await ObradiAsync(args, stoppingToken);
        _channel.BasicConsume(queue: QueueNames.Email, autoAck: false, consumer: consumer);
        _logger.LogInformation("eKafic.Worker sluša red {Queue}.", QueueNames.Email);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    /// <summary>
    /// Logira prekid i ponovno uspostavljanje veze, kao i greške unutar handlera poruka,
    /// kako worker ne bi "tiho" prestao obrađivati poruke.
    /// </summary>
    private void PratiStanjeVeze(IConnection connection, IModel channel, CancellationToken stoppingToken)
    {
        connection.ConnectionShutdown += (_, e) =>
        {
            if (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning("Veza sa RabbitMQ-om je prekinuta ({Kod} {Razlog}); slijedi automatsko ponovno povezivanje.", e.ReplyCode, e.ReplyText);
            }
        };

        if (connection is IAutorecoveringConnection oporavak)
        {
            oporavak.RecoverySucceeded += (_, _) => _logger.LogInformation("Veza sa RabbitMQ-om je ponovo uspostavljena.");
            oporavak.ConnectionRecoveryError += (_, e) => _logger.LogError(e.Exception, "Ponovno povezivanje sa RabbitMQ-om nije uspjelo.");
        }

        channel.CallbackException += (_, e) => _logger.LogError(e.Exception, "Greška pri obradi poruke iz reda {Queue}.", QueueNames.Email);
    }

    private async Task ObradiAsync(BasicDeliverEventArgs args, CancellationToken ct)
    {
        EmailMessage? message;
        try
        {
            message = JsonSerializer.Deserialize<EmailMessage>(Encoding.UTF8.GetString(args.Body.Span));
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Poruka {Tag} nije ispravan JSON i odbacuje se.", args.DeliveryTag);
            _channel!.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
            return;
        }

        if (message == null || string.IsNullOrWhiteSpace(message.To))
        {
            _logger.LogError("Poruka {Tag} nema primaoca i odbacuje se.", args.DeliveryTag);
            _channel!.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
            return;
        }

        try
        {
            for (var pokusaj = 1; ; pokusaj++)
            {
                try
                {
                    await _sender.SendAsync(message, ct);
                    _channel!.BasicAck(args.DeliveryTag, multiple: false);
                    return;
                }
                catch (Exception ex) when (ex is not OperationCanceledException && pokusaj <= PauzePonavljanja.Length)
                {
                    var pauza = PauzePonavljanja[pokusaj - 1];
                    _logger.LogWarning(ex, "Slanje e-maila ({To}, {Subject}) nije uspjelo, pokušaj {Pokusaj}; novi pokušaj za {Sekunde} s.",
                        message.To, message.Subject, pokusaj, pauza.TotalSeconds);
                    await Task.Delay(pauza, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Slanje e-maila ({To}, {Subject}) nije uspjelo ni nakon {Broj} pokušaja; poruka se odbacuje.",
                        message.To, message.Subject, pokusaj);
                    _channel!.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Worker se gasi: poruka se vraća u red i obrađuje nakon ponovnog pokretanja.
            _logger.LogInformation("Worker se zaustavlja; poruka {Tag} se vraća u red.", args.DeliveryTag);
            _channel!.BasicNack(args.DeliveryTag, multiple: false, requeue: true);
        }
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
