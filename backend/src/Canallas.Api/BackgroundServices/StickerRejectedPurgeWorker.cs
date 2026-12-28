namespace Canallas.Api.BackgroundServices;

public sealed class StickerRejectedPurgeWorker(IServiceScopeFactory scopeFactory,
                                               ILogger<StickerRejectedPurgeWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);
    private const int BatchSize = 25;

    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<StickerRejectedPurgeWorker> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();

                var purge = scope.ServiceProvider.GetRequiredService<Services.Interfaces.IStickerRejectedPurgeService>();

                var processed = await purge.ProcessDuePurgesAsync(BatchSize, stoppingToken);

                if (processed > 0)
                {
                    _logger.LogInformation("Processed {Count} due rejected-metadata purge jobs.", processed);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "Rejected metadata purge worker iteration failed.");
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