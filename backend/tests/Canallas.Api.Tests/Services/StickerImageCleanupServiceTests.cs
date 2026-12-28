using Canallas.Api.Domain;
using Canallas.Api.Services;
using Canallas.Api.Services.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Canallas.Api.Tests.Services;

public class StickerImageCleanupServiceTests
{
    [Fact]
    public async Task CleanupImmediatelyAsync_marks_completed_when_storage_delete_succeeds()
    {
        var doc = CreatePending("s1");
        doc.Status = StickerStatus.Rejected;
        doc.ImageCleanupStatus = ImageCleanupStatus.Pending;
        doc.ImageCleanupNextAttemptAt = DateTime.UtcNow;

        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.GetByIdAsync("s1", It.IsAny<CancellationToken>())).ReturnsAsync(doc);
        repository.Setup(r => r.MarkCleanupCompletedAsync("s1", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var store = new Mock<IStickerImageStore>();
        store.Setup(s => s.DeleteAsync(doc.StorageObjectPath, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var service = new StickerImageCleanupService(repository.Object, store.Object, NullLogger<StickerImageCleanupService>.Instance);
        var outcome = await service.CleanupImmediatelyAsync("s1", CancellationToken.None);

        Assert.Equal(ImageCleanupOutcome.Completed, outcome);
        repository.Verify(r => r.MarkCleanupCompletedAsync("s1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CleanupImmediatelyAsync_schedules_retry_on_storage_failure()
    {
        var doc = CreatePending("s2");
        doc.Status = StickerStatus.Deleted;
        doc.ImageCleanupStatus = ImageCleanupStatus.Pending;
        doc.ImageCleanupAttemptCount = 1;
        doc.ImageCleanupNextAttemptAt = DateTime.UtcNow;

        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.GetByIdAsync("s2", It.IsAny<CancellationToken>())).ReturnsAsync(doc);
        repository.Setup(r => r.RecordCleanupRetryAsync(
                "s2",
                2,
                StickerImageCleanupService.StorageErrorCode,
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var store = new Mock<IStickerImageStore>();
        store.Setup(s => s.DeleteAsync(doc.StorageObjectPath, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("storage down"));

        var service = new StickerImageCleanupService(repository.Object, store.Object, NullLogger<StickerImageCleanupService>.Instance);
        var outcome = await service.CleanupImmediatelyAsync("s2", CancellationToken.None);

        Assert.Equal(ImageCleanupOutcome.ScheduledForRetry, outcome);
    }

    [Fact]
    public async Task ProcessDueCleanupsAsync_processes_batch_from_repository()
    {
        var doc = CreatePending("due-1");
        doc.Status = StickerStatus.Rejected;
        doc.ImageCleanupStatus = ImageCleanupStatus.Pending;

        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.GetDueCleanupDocumentsAsync(It.IsAny<DateTime>(), 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<StickerDocument> { doc });
        repository.Setup(r => r.MarkCleanupCompletedAsync("due-1", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var store = new Mock<IStickerImageStore>();
        store.Setup(s => s.DeleteAsync(doc.StorageObjectPath, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var service = new StickerImageCleanupService(repository.Object, store.Object, NullLogger<StickerImageCleanupService>.Instance);
        var processed = await service.ProcessDueCleanupsAsync(10, CancellationToken.None);

        Assert.Equal(1, processed);
    }

    private static StickerDocument CreatePending(string id) =>
        StickerDocument.CreatePending(id, 40.4, -3.7, "stickers/x/y.jpg", "image/jpeg", 100, DateTime.UtcNow);
}
