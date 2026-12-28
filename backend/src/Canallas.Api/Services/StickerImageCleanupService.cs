using Canallas.Api.Domain;
using Canallas.Api.Services.Interfaces;

namespace Canallas.Api.Services;

public sealed class StickerImageCleanupService(IStickerRepository repository,
                                               IStickerImageStore imageStore,
                                               ILogger<StickerImageCleanupService> logger) : IStickerImageCleanupService
{
    public const string StorageErrorCode = "storage_error";
    private const int WorkerConcurrency = 3;

    private readonly IStickerRepository _repository = repository;
    private readonly IStickerImageStore _imageStore = imageStore;
    private readonly ILogger<StickerImageCleanupService> _logger = logger;

    public async Task<ImageCleanupOutcome> CleanupImmediatelyAsync(string stickerId, CancellationToken cancellationToken)
    {
        var document = await _repository.GetByIdAsync(stickerId, cancellationToken);

        if (document is null)
        {
            return ImageCleanupOutcome.NotFound;
        }

        return await TryCleanupDocumentAsync(document, cancellationToken);
    }

    public async Task<int> ProcessDueCleanupsAsync(int batchSize, CancellationToken cancellationToken)
    {
        var due = await _repository.GetDueCleanupDocumentsAsync(DateTime.UtcNow, batchSize, cancellationToken);

        if (due.Count == 0)
        {
            return 0;
        }

        using var gate = new SemaphoreSlim(WorkerConcurrency);

        var tasks = due.Select(async document =>
        {
            await gate.WaitAsync(cancellationToken);

            try
            {
                await TryCleanupDocumentAsync(document, cancellationToken);
            }
            finally
            {
                gate.Release();
            }
        });

        await Task.WhenAll(tasks);

        return due.Count;
    }

    private async Task<ImageCleanupOutcome> TryCleanupDocumentAsync(StickerDocument document, CancellationToken cancellationToken)
    {
        if (document.ImageCleanupStatus == ImageCleanupStatus.Completed)
        {
            return ImageCleanupOutcome.Completed;
        }

        if (document.ImageCleanupStatus != ImageCleanupStatus.Pending)
        {
            return ImageCleanupOutcome.ScheduledForRetry;
        }

        if (string.IsNullOrWhiteSpace(document.StorageObjectPath))
        {
            await _repository.MarkCleanupCompletedAsync(document.Id, cancellationToken);

            return ImageCleanupOutcome.Completed;
        }

        try
        {
            await _imageStore.DeleteAsync(document.StorageObjectPath, cancellationToken);

            await _repository.MarkCleanupCompletedAsync(document.Id, cancellationToken);

            _logger.LogInformation("Image cleanup completed for sticker {StickerId} on attempt {AttemptCount}.",
                                   document.Id,
                                   document.ImageCleanupAttemptCount);

            return ImageCleanupOutcome.Completed;
        }
        catch (Exception exception)
        {
            var attemptCount = document.ImageCleanupAttemptCount + 1;

            var nextAttempt = ImageCleanupDelays.ComputeNextAttemptUtc(document.ImageCleanupAttemptCount, DateTime.UtcNow);

            await _repository.RecordCleanupRetryAsync(document.Id, attemptCount, StorageErrorCode, nextAttempt, cancellationToken);

            _logger.LogWarning(exception,
                               "Image cleanup scheduled for retry for sticker {StickerId}; attempt {AttemptCount}.",
                               document.Id,
                               attemptCount);

            return ImageCleanupOutcome.ScheduledForRetry;
        }
    }
}