using eKafic.Model.Exceptions;
using eKafic.Services.Interfaces;

namespace eKafic.API.Infrastructure;

/// <summary>
/// Automatsko treniranje modela preporuke: pri pokretanju (ako modela nema) i zatim svakog sata provjerava da li je
/// aktivni model stariji od AppConstants.PreporukeTreningIntervalSati; ako jeste, trenira novi na trenutnim podacima.
/// </summary>
public class PreporukeTreningHostedService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PreporukeTreningHostedService> _logger;

    public PreporukeTreningHostedService(IServiceScopeFactory scopeFactory, ILogger<PreporukeTreningHostedService> logger)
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
                var service = scope.ServiceProvider.GetRequiredService<IPreporukaModelService>();
                if (await service.TrebaTreniratiAsync(stoppingToken))
                {
                    await service.TrenirajAsync(null, stoppingToken);
                }
            }
            catch (BusinessException ex)
            {
                _logger.LogWarning("Model preporuke nije istreniran: {Razlog}", ex.Message);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Greška pri automatskom treniranju modela preporuke.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
