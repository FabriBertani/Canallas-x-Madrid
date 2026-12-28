using Canallas.Api.Domain;

namespace Canallas.Api.Services.Interfaces;

public interface IStickerRepository
{
    Task CreatePendingAsync(StickerDocument document, CancellationToken cancellationToken);

    Task<StickerDocument?> GetByIdAsync(string id, CancellationToken cancellationToken);

    Task<StickerQueryPage> GetApprovedInBoundsAsync(double west, double south, double east, double north,
                                                        string? cursor, CancellationToken cancellationToken);

    /// <summary>
    /// Loads approved stickers ordered by latitude, longitude, and id.
    /// Stops once <paramref name="maxPins"/> is exceeded and reports <see cref="ApprovedStickerListing.ExceededCap"/>.
    /// </summary>
    Task<ApprovedStickerListing> ListApprovedAsync(int maxPins, CancellationToken cancellationToken);

    Task<StickerQueryPage> GetByStatusAsync(StickerStatus status, string? cursor, CancellationToken cancellationToken);

    Task<ModerationTransitionResult> TryApproveAsync(string id, string reviewedByUid, DateTime reviewedAtUtc,
                                                        CancellationToken cancellationToken);

    Task<ModerationTransitionResult> TryRejectAsync(string id, string reviewedByUid, DateTime reviewedAtUtc,
                                                        DateTime cleanupScheduledAtUtc, CancellationToken cancellationToken);

    Task<ModerationTransitionResult> TryMarkDeletedAsync(string id, string reviewedByUid, DateTime deletedAtUtc,
                                                            DateTime cleanupScheduledAtUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<StickerDocument>> GetDueCleanupDocumentsAsync(DateTime utcNow, int limit, CancellationToken cancellationToken);

    Task RecordCleanupRetryAsync(string id, int attemptCount, string safeErrorCode, DateTime nextAttemptUtc, CancellationToken cancellationToken);

    Task MarkCleanupCompletedAsync(string id, CancellationToken cancellationToken);

    Task<IReadOnlyList<StickerDocument>> GetRejectedDocumentsDueForPurgeAsync(DateTime reviewedBeforeUtc, int limit,
        CancellationToken cancellationToken);

    Task DeleteByIdsAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken);
}