using Canallas.Api.Domain;
using Canallas.Api.Errors;
using Canallas.Api.Services;
using Canallas.Api.Services.Interfaces;
using Moq;

namespace Canallas.Api.Tests.Services;

public class AdminImageAccessTests
{
    [Fact]
    public async Task Rejected_sticker_is_not_admin_imageInspectable_even_if_cleanup_pending()
    {
        var rejected = StickerDocument.CreatePending("r1", 40.4, -3.7, "stickers/r1/a.jpg", "image/jpeg", 1, DateTime.UtcNow);
        rejected.Status = StickerStatus.Rejected;
        rejected.ImageCleanupStatus = ImageCleanupStatus.Pending;

        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.GetByIdAsync("r1", It.IsAny<CancellationToken>())).ReturnsAsync(rejected);
        var store = new Mock<IStickerImageStore>(MockBehavior.Strict);
        var service = new StickerImageQueryService(repository.Object, store.Object, PublicCacheFactory.ImageCache());

        await Assert.ThrowsAsync<ApiNotFoundException>(() =>
            service.GetAdminInspectableImageAsync("r1", CancellationToken.None));
    }

    [Fact]
    public async Task Pending_sticker_can_be_retrieved_by_admin_image_query()
    {
        var pending = StickerDocument.CreatePending("p1", 40.4, -3.7, "stickers/p1/a.jpg", "image/jpeg", 1, DateTime.UtcNow);
        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.GetByIdAsync("p1", It.IsAny<CancellationToken>())).ReturnsAsync(pending);
        var store = new Mock<IStickerImageStore>();
        store.Setup(s => s.OpenReadAsync("stickers/p1/a.jpg", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StickerImageContent
            {
                Content = new MemoryStream([0xFF, 0xD8]),
                ContentType = "image/jpeg",
            });

        var cache = PublicCacheFactory.ImageCache();
        var service = new StickerImageQueryService(repository.Object, store.Object, cache);
        var content = await service.GetAdminInspectableImageAsync("p1", CancellationToken.None);
        Assert.Equal("image/jpeg", content.ContentType);
        Assert.Null(cache.TryOpen("p1"));
    }
}
