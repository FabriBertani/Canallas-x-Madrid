namespace Canallas.Api.Authentication;

public sealed class FirebaseSigningKeyRefreshWorker(FirebaseSigningKeyCache cache,
                                                    ILogger<FirebaseSigningKeyRefreshWorker> logger) : BackgroundService
{
    private readonly FirebaseSigningKeyCache _cache = cache;
    private readonly ILogger<FirebaseSigningKeyRefreshWorker> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RefreshOnceSafeAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var delaySeconds = Math.Max(60, _cache.RefreshMaxAgeSeconds);
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            if (_cache.ShouldRefresh())
            {
                await RefreshOnceSafeAsync(stoppingToken);
            }
        }
    }

    private async Task RefreshOnceSafeAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _cache.RefreshAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Firebase signing key refresh failed.");
        }
    }
}