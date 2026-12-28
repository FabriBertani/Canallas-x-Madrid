namespace Canallas.Api.BackgroundServices;

public sealed class StickerImageCleanupWorker(IServiceScopeFactory scopeFactory,
                                              ILogger<StickerImageCleanupWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);
    private const int BatchSize = 25;

    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<StickerImageCleanupWorker> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();

                var cleanup = scope.ServiceProvider.GetRequiredService<Services.Interfaces.IStickerImageCleanupService>();

                var processed = await cleanup.ProcessDueCleanupsAsync(BatchSize, stoppingToken);

                if (processed > 0)
                {
                    _logger.LogInformation("Processed {Count} due image cleanup jobs.", processed);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "Sticker image cleanup worker iteration failed.");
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