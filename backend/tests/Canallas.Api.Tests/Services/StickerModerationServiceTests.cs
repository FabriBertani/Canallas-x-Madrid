using Canallas.Api.Domain;
using Canallas.Api.Errors;
using Canallas.Api.Services;
using Canallas.Api.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Moq;

namespace Canallas.Api.Tests.Services;

public class StickerModerationServiceTests
{
    [Theory]
    [InlineData("rejected")]
    [InlineData("deleted")]
    public void ParseQueueStatus_rejects_non_listable_statuses(string status)
    {
        Assert.Throws<ApiValidationException>(() => StickerModerationService.ParseQueueStatus(status));
    }

    [Theory]
    [InlineData("pending")]
    [InlineData("approved")]
    public void ParseQueueStatus_accepts_listable_statuses(string status)
    {
        Assert.Equal(status, StickerModerationService.ParseQueueStatus(status).ToFirestoreValue());
    }

    [Fact]
    public async Task RejectAsync_returns_202_and_hides_image_when_cleanup_retry_required()
    {
        var doc = CreatePending("sticker-1");
        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.TryRejectAsync("sticker-1", "admin-uid", It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModerationTransitionResult.Success);
        repository.Setup(r => r.GetByIdAsync("sticker-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                doc.Status = StickerStatus.Rejected;
                doc.ImageCleanupStatus = ImageCleanupStatus.Pending;
                return doc;
            });

        var cleanup = new Mock<IStickerImageCleanupService>();
        cleanup.Setup(c => c.CleanupImmediatelyAsync("sticker-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImageCleanupOutcome.ScheduledForRetry);

        var moderation = PublicCacheFactory.Moderation(repository.Object, cleanup.Object);
        var result = await moderation.RejectAsync("sticker-1", "admin-uid", CancellationToken.None);

        Assert.Equal(StatusCodes.Status202Accepted, result.StatusCode);

        repository.Setup(r => r.GetByStatusAsync(StickerStatus.Rejected, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StickerQueryPage { Documents = [doc], NextCursor = null });
        var queue = await moderation.GetQueueAsync(StickerStatus.Rejected, null, CancellationToken.None);
        Assert.False(queue.Items[0].ImageAvailable);
        Assert.Null(queue.Items[0].ImagePath);
    }

    [Fact]
    public async Task ApproveAsync_throws_conflict_when_not_pending()
    {
        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.TryApproveAsync("x", "admin", It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModerationTransitionResult.Conflict);

        var moderation = PublicCacheFactory.Moderation(repository.Object, Mock.Of<IStickerImageCleanupService>());
        await Assert.ThrowsAsync<ApiConflictException>(() =>
            moderation.ApproveAsync("x", "admin", CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_is_idempotent_for_already_deleted_record()
    {
        var deleted = CreatePending("d1");
        deleted.Status = StickerStatus.Deleted;
        deleted.ImageCleanupStatus = ImageCleanupStatus.Completed;

        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.GetByIdAsync("d1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(deleted);

        var moderation = PublicCacheFactory.Moderation(repository.Object, Mock.Of<IStickerImageCleanupService>());
        var result = await moderation.DeleteAsync("d1", "admin", CancellationToken.None);
        Assert.Equal(StatusCodes.Status204NoContent, result.StatusCode);
        repository.Verify(r => r.TryMarkDeletedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ApproveAsync_drops_the_pin_snapshot_and_reject_does_not()
    {
        var document = CreatePending("a1");
        document.Status = StickerStatus.Approved;
        var listCalls = 0;
        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.ListApprovedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                listCalls++;
                return new ApprovedStickerListing { Documents = [document], ExceededCap = false };
            });
        repository.Setup(r => r.TryApproveAsync("a1", "admin", It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModerationTransitionResult.Success);
        repository.Setup(r => r.TryRejectAsync("a1", "admin", It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModerationTransitionResult.Success);
        repository.Setup(r => r.GetByIdAsync("a1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(document);

        var payload = new byte[] { 4, 5, 6 };
        var store = new Mock<IStickerImageStore>();
        store.Setup(s => s.OpenReadAsync(document.StorageObjectPath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StickerImageContent
            {
                Content = new MemoryStream(payload),
                ContentType = "image/jpeg",
            });

        var pinCache = PublicCacheFactory.PinCache(repository.Object);
        var imageCache = PublicCacheFactory.ImageCache();
        var query = new StickerQueryService(repository.Object, pinCache);
        var images = new StickerImageQueryService(repository.Object, store.Object, imageCache);
        await query.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);
        await images.GetApprovedImageAsync("a1", CancellationToken.None);

        var cleanup = new Mock<IStickerImageCleanupService>();
        cleanup.Setup(c => c.CleanupImmediatelyAsync("a1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImageCleanupOutcome.Completed);
        var moderation = PublicCacheFactory.Moderation(repository.Object, cleanup.Object, pinCache, imageCache);

        await moderation.RejectAsync("a1", "admin", CancellationToken.None);
        await query.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);
        await images.GetApprovedImageAsync("a1", CancellationToken.None);

        Assert.Equal(1, listCalls);
        store.Verify(s => s.OpenReadAsync(document.StorageObjectPath, It.IsAny<CancellationToken>()), Times.Once);

        await moderation.ApproveAsync("a1", "admin", CancellationToken.None);
        await query.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);

        Assert.Equal(2, listCalls);
    }

    [Fact]
    public async Task DeleteAsync_drops_the_pin_snapshot_and_cached_image()
    {
        var document = CreatePending("a1");
        document.Status = StickerStatus.Approved;
        var listCalls = 0;
        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.ListApprovedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                listCalls++;
                return new ApprovedStickerListing { Documents = [document], ExceededCap = false };
            });
        repository.Setup(r => r.GetByIdAsync("a1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => document);
        repository.Setup(r => r.TryMarkDeletedAsync("a1", "admin", It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModerationTransitionResult.Success)
            .Callback(() =>
            {
                document.Status = StickerStatus.Deleted;
                document.ImageCleanupStatus = ImageCleanupStatus.Completed;
            });

        var store = new Mock<IStickerImageStore>();
        store.Setup(s => s.OpenReadAsync(document.StorageObjectPath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StickerImageContent
            {
                Content = new MemoryStream([1, 2, 3]),
                ContentType = "image/jpeg",
            });

        var pinCache = PublicCacheFactory.PinCache(repository.Object);
        var imageCache = PublicCacheFactory.ImageCache();
        var query = new StickerQueryService(repository.Object, pinCache);
        var images = new StickerImageQueryService(repository.Object, store.Object, imageCache);
        await query.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);
        await images.GetApprovedImageAsync("a1", CancellationToken.None);

        var cleanup = new Mock<IStickerImageCleanupService>();
        cleanup.Setup(c => c.CleanupImmediatelyAsync("a1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImageCleanupOutcome.Completed);
        var moderation = PublicCacheFactory.Moderation(repository.Object, cleanup.Object, pinCache, imageCache);

        var result = await moderation.DeleteAsync("a1", "admin", CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, result.StatusCode);
        await Assert.ThrowsAsync<ApiNotFoundException>(() => images.GetApprovedImageAsync("a1", CancellationToken.None));
        store.Verify(s => s.OpenReadAsync(document.StorageObjectPath, It.IsAny<CancellationToken>()), Times.Once);

        await query.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);
        Assert.Equal(2, listCalls);
    }

    [Fact]
    public async Task ApproveAsync_conflict_keeps_the_pin_snapshot()
    {
        var document = CreatePending("a1");
        document.Status = StickerStatus.Approved;
        var listCalls = 0;
        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.ListApprovedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                listCalls++;
                return new ApprovedStickerListing { Documents = [document], ExceededCap = false };
            });
        repository.Setup(r => r.TryApproveAsync("a1", "admin", It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModerationTransitionResult.Conflict);

        var pinCache = PublicCacheFactory.PinCache(repository.Object);
        var query = new StickerQueryService(repository.Object, pinCache);
        await query.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);

        var moderation = PublicCacheFactory.Moderation(repository.Object, Mock.Of<IStickerImageCleanupService>(), pinCache);
        await Assert.ThrowsAsync<ApiConflictException>(() => moderation.ApproveAsync("a1", "admin", CancellationToken.None));
        await query.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);

        Assert.Equal(1, listCalls);
    }

    private static StickerDocument CreatePending(string id) =>
        StickerDocument.CreatePending(id, 40.4, -3.7, "stickers/x/y.jpg", "image/jpeg", 100, DateTime.UtcNow);
}
