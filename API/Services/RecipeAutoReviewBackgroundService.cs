using Business.Interfaces;

namespace API.Services;

/// <summary>
/// Bekleyen kullanıcı tariflerini her 10 saniyede bir kontrol edip 1 dakikasını dolduranları otomatik değerlendiren arka plan servisi.
/// </summary>
public class RecipeAutoReviewBackgroundService : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RecipeAutoReviewBackgroundService> _logger;

    public RecipeAutoReviewBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<RecipeAutoReviewBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var moderationService = scope.ServiceProvider.GetRequiredService<IRecipeModerationService>();
                var processed = await moderationService.ProcessPendingRecipesAsync(stoppingToken);
                if (processed > 0)
                {
                    _logger.LogInformation("{Count} adet bekleyen tarif otomatik olarak değerlendirildi.", processed);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Otomatik tarif inceleme görevi sırasında beklenmedik hata oluştu.");
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
