using Canallas.Api.Domain;
using Canallas.Api.Services;
using Canallas.Api.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;

namespace Canallas.Api.Tests.Services;

public class StickerRejectedPurgeServiceTests
{
    [Fact]
    public async Task ProcessDuePurgesAsync_deletes_due_documents()
    {
        var due = new[]
        {
            StickerDocument.CreatePending("r1", 40.4, -3.7, "stickers/r1.jpg", "image/jpeg", 10, DateTime.UtcNow),
            StickerDocument.CreatePending("r2", 40.5, -3.8, "stickers/r2.jpg", "image/jpeg", 10, DateTime.UtcNow),
        };

        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.GetRejectedDocumentsDueForPurgeAsync(
                It.IsAny<DateTime>(),
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(due);
        repository.Setup(r => r.DeleteByIdsAsync(
                It.Is<IReadOnlyList<string>>(ids => ids.Count == 2 && ids[0] == "r1" && ids[1] == "r2"),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = new StickerRejectedPurgeService(repository.Object, Mock.Of<ILogger<StickerRejectedPurgeService>>());
        var processed = await service.ProcessDuePurgesAsync(10, CancellationToken.None);

        Assert.Equal(2, processed);
        repository.VerifyAll();
    }

    [Fact]
    public async Task ProcessDuePurgesAsync_returns_zero_when_nothing_is_due()
    {
        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.GetRejectedDocumentsDueForPurgeAsync(
                It.IsAny<DateTime>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<StickerDocument>());

        var service = new StickerRejectedPurgeService(repository.Object, Mock.Of<ILogger<StickerRejectedPurgeService>>());
        var processed = await service.ProcessDuePurgesAsync(25, CancellationToken.None);

        Assert.Equal(0, processed);
        repository.Verify(r => r.DeleteByIdsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}