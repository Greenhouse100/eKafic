using eKafic.Services.Interfaces;

namespace eKafic.API.Infrastructure;

/// <summary>
/// Pozadinski posao (svake minute): šalje podsjetnike za potvrđene rezervacije koje počinju
/// u naredna 2 sata i automatski odbija zahtjeve koji nisu obrađeni do početka termina.
/// </summary>
public class RezervacijeHostedService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RezervacijeHostedService> _logger;

    public RezervacijeHostedService(IServiceScopeFactory scopeFactory, ILogger<RezervacijeHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IRezervacijaPozadinskiService>();

                var podsjetnici = await service.PosaljiPodsjetnikeAsync(stoppingToken);
                var odbijene = await service.OdbijIstekleZahtjeveAsync(stoppingToken);
                if (podsjetnici + odbijene > 0)
                {
                    _logger.LogInformation("Pozadinska obrada: {Podsjetnici} podsjetnika, {Odbijene} automatski odbijenih zahtjeva.", podsjetnici, odbijene);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Greška u pozadinskoj obradi rezervacija.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
