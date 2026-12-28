using Canallas.Api.Authorization;
using Canallas.Api.Domain;
using Canallas.Api.Services;
using Canallas.Api.Services.Interfaces;
using Moq;

namespace Canallas.Api.Tests.Controllers;

public class AdminStickerControllerTests
{
    [Fact]
    public async Task Admin_queue_returns_safe_metadata_without_storage_paths()
    {
        var pending = StickerDocument.CreatePending("p1", 40.4, -3.7, "stickers/p1/private.jpg", "image/jpeg", 80, DateTime.UtcNow);
        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.GetByStatusAsync(StickerStatus.Pending, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StickerQueryPage { Documents = [pending], NextCursor = null });

        var moderation = PublicCacheFactory.Moderation(repository.Object, Mock.Of<IStickerImageCleanupService>());
        var list = await moderation.GetQueueAsync(StickerStatus.Pending, null, CancellationToken.None);

        Assert.True(list.Items[0].ImageAvailable);
        Assert.Equal("/api/admin/stickers/p1/image", list.Items[0].ImagePath);
        Assert.Equal("pending", list.Items[0].Status);
    }
}
