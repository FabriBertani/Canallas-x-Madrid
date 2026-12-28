using Canallas.Api.Contracts;
using Canallas.Api.Domain;
using Canallas.Api.Errors;
using Canallas.Api.Services.Interfaces;

namespace Canallas.Api.Services;

public sealed class StickerModerationService(IStickerRepository repository,
                                                 IStickerImageCleanupService cleanupService,
                                                 ApprovedPinSnapshotCache pinCache,
                                                 ApprovedImageCache imageCache)
{
    private readonly IStickerRepository _repository = repository;
    private readonly IStickerImageCleanupService _cleanupService = cleanupService;
    private readonly ApprovedPinSnapshotCache _pinCache = pinCache;
    private readonly ApprovedImageCache _imageCache = imageCache;

    public static StickerStatus ParseQueueStatus(string status)
    {
        StickerStatus parsed;

        try
        {
            parsed = FirestoreValueSerializer.ParseStickerStatus(status);
        }
        catch (ArgumentException)
        {
            throw new ApiValidationException("Invalid moderation status.");
        }

        if (parsed is StickerStatus.Rejected or StickerStatus.Deleted)
        {
            throw new ApiValidationException("Invalid moderation status.");
        }

        return parsed;
    }

    public async Task<AdminStickerListResponse> GetQueueAsync(StickerStatus status, string? cursor, CancellationToken cancellationToken)
    {
        StickerQueryPage page;

        try
        {
            page = await _repository.GetByStatusAsync(status, cursor, cancellationToken);
        }
        catch (FormatException)
        {
            throw new ApiValidationException("Invalid continuation cursor.");
        }

        return new AdminStickerListResponse
        {
            Items = page.Documents.Select(AdminStickerMapper.ToAdminResponse).ToList(),
            NextCursor = page.NextCursor,
        };
    }

    public async Task<ModerationActionResult> ApproveAsync(string id, string reviewedByUid, CancellationToken cancellationToken)
    {
        var reviewedAt = DateTime.UtcNow;

        var transition = await _repository.TryApproveAsync(id, reviewedByUid, reviewedAt, cancellationToken);

        EnsureTransition(transition);

        _pinCache.Invalidate();

        var document = await RequireDocumentAsync(id, cancellationToken);

        return new ModerationActionResult
        {
            StatusCode = StatusCodes.Status200OK,
            Response = ToActionResponse(document),
        };
    }

    public async Task<ModerationActionResult> RejectAsync(string id, string reviewedByUid, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var transition = await _repository.TryRejectAsync(id, reviewedByUid, now, now, cancellationToken);

        EnsureTransition(transition);

        var cleanup = await _cleanupService.CleanupImmediatelyAsync(id, cancellationToken);

        var document = await RequireDocumentAsync(id, cancellationToken);

        return new ModerationActionResult
        {
            StatusCode = cleanup == ImageCleanupOutcome.Completed
                ? StatusCodes.Status200OK
                : StatusCodes.Status202Accepted,
            Response = ToActionResponse(document),
        };
    }

    public async Task<ModerationActionResult> DeleteAsync(string id, string reviewedByUid, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(id, cancellationToken)
                        ?? throw new ApiNotFoundException();

        if (existing.Status == StickerStatus.Deleted)
        {
            DropPublicRead(id);

            return BuildDeleteResult(existing);
        }

        var now = DateTime.UtcNow;

        var transition = await _repository.TryMarkDeletedAsync(id, reviewedByUid, now, now, cancellationToken);

        EnsureTransition(transition);

        DropPublicRead(id);

        var cleanup = await _cleanupService.CleanupImmediatelyAsync(id, cancellationToken);

        var document = await RequireDocumentAsync(id, cancellationToken);

        if (cleanup == ImageCleanupOutcome.Completed)
        {
            return new ModerationActionResult { StatusCode = StatusCodes.Status204NoContent };
        }

        return new ModerationActionResult
        {
            StatusCode = StatusCodes.Status202Accepted,
            Response = ToActionResponse(document),
        };
    }

    private void DropPublicRead(string id)
    {
        _pinCache.Invalidate();
        _imageCache.Invalidate(id);
    }

    private static ModerationActionResult BuildDeleteResult(StickerDocument document)
    {
        if (document.ImageCleanupStatus == ImageCleanupStatus.Completed)
        {
            return new ModerationActionResult { StatusCode = StatusCodes.Status204NoContent };
        }

        return new ModerationActionResult
        {
            StatusCode = StatusCodes.Status202Accepted,
            Response = ToActionResponse(document),
        };
    }

    private async Task<StickerDocument> RequireDocumentAsync(string id, CancellationToken cancellationToken)
    {
        var document = await _repository.GetByIdAsync(id, cancellationToken)
                        ?? throw new ApiNotFoundException();

        return document;
    }

    private static void EnsureTransition(ModerationTransitionResult transition)
    {
        switch (transition)
        {
            case ModerationTransitionResult.NotFound:
                throw new ApiNotFoundException();
            case ModerationTransitionResult.Conflict:
                throw new ApiConflictException();
        }
    }

    private static AdminModerationActionResponse ToActionResponse(StickerDocument document) =>
        new()
        {
            Id = document.Id,
            Status = document.Status.ToFirestoreValue(),
            ImageCleanupStatus = document.ImageCleanupStatus.ToFirestoreValue(),
        };
}