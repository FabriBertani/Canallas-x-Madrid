using Canallas.Api.Services.Interfaces;

namespace Canallas.Api.Services;

public sealed class StickerRejectedPurgeService(IStickerRepository repository,
                                                ILogger<StickerRejectedPurgeService> logger) : IStickerRejectedPurgeService
{
    private static readonly TimeSpan RetentionPeriod = TimeSpan.FromDays(7);

    private readonly IStickerRepository _repository = repository;
    private readonly ILogger<StickerRejectedPurgeService> _logger = logger;

    public async Task<int> ProcessDuePurgesAsync(int batchSize, CancellationToken cancellationToken)
    {
        var reviewedBeforeUtc = DateTime.UtcNow.Subtract(RetentionPeriod);

        var due = await _repository.GetRejectedDocumentsDueForPurgeAsync(reviewedBeforeUtc, batchSize, cancellationToken);

        if (due.Count == 0)
        {
            return 0;
        }

        await _repository.DeleteByIdsAsync(due.Select(document => document.Id).ToList(), cancellationToken);

        _logger.LogInformation("Purged {Count} rejected sticker metadata records past retention.", due.Count);

        return due.Count;
    }
}