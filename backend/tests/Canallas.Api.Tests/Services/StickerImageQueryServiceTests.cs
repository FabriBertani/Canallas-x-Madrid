using Canallas.Api.Domain;
using Canallas.Api.Errors;
using Canallas.Api.Services;
using Canallas.Api.Services.Interfaces;
using Moq;

namespace Canallas.Api.Tests.Services;

public class StickerImageQueryServiceTests
{
    [Theory]
    [InlineData(StickerStatus.Pending)]
    [InlineData(StickerStatus.Rejected)]
    [InlineData(StickerStatus.Deleted)]
    public async Task GetApprovedImageAsync_returns_not_found_for_non_approved(StickerStatus status)
    {
        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.GetByIdAsync("x", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StickerDocument
            {
                Id = "x",
                Status = status,
                StorageObjectPath = "stickers/x/a.jpg",
                ContentType = "image/jpeg",
                CreatedAt = DateTime.UtcNow,
            });

        var imageStore = new Mock<IStickerImageStore>(MockBehavior.Strict);
        var cache = PublicCacheFactory.ImageCache();
        var service = new StickerImageQueryService(repository.Object, imageStore.Object, cache);
        await Assert.ThrowsAsync<ApiNotFoundException>(() =>
            service.GetApprovedImageAsync("x", CancellationToken.None));
        Assert.Null(cache.TryOpen("x"));
    }

    [Fact]
    public async Task Second_read_reuses_cached_bytes_after_the_first_stream_is_disposed()
    {
        var approved = Approved("a");
        var payload = new byte[] { 9, 8, 7 };
        var repository = new Mock<IStickerRepository>(MockBehavior.Strict);
        repository.Setup(r => r.GetByIdAsync("a", It.IsAny<CancellationToken>()))
            .ReturnsAsync(approved);
        var store = new Mock<IStickerImageStore>(MockBehavior.Strict);
        store.Setup(s => s.OpenReadAsync(approved.StorageObjectPath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StickerImageContent
            {
                Content = new MemoryStream(payload),
                ContentType = "image/png",
            });

        var service = new StickerImageQueryService(repository.Object, store.Object, PublicCacheFactory.ImageCache());
        var first = await service.GetApprovedImageAsync("a", CancellationToken.None);
        var firstBytes = Read(first);
        await first.DisposeAsync();

        var second = await service.GetApprovedImageAsync("a", CancellationToken.None);

        Assert.Equal(payload, firstBytes);
        Assert.Equal(payload, Read(second));
        Assert.Equal("image/png", second.ContentType);
        repository.Verify(r => r.GetByIdAsync("a", It.IsAny<CancellationToken>()), Times.Once);
        store.Verify(s => s.OpenReadAsync(approved.StorageObjectPath, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task In_flight_download_is_not_written_after_invalidation()
    {
        var approved = Approved("a");
        var reads = 0;
        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.GetByIdAsync("a", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                reads++;
                return approved;
            });

        var cache = PublicCacheFactory.ImageCache();
        var store = new Mock<IStickerImageStore>();
        store.Setup(s => s.OpenReadAsync(approved.StorageObjectPath, It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                cache.Invalidate("a");

                return Task.FromResult<StickerImageContent?>(new StickerImageContent
                {
                    Content = new MemoryStream([1, 2, 3, 4]),
                    ContentType = "image/jpeg",
                });
            });

        var service = new StickerImageQueryService(repository.Object, store.Object, cache);
        var first = await service.GetApprovedImageAsync("a", CancellationToken.None);

        Assert.Equal([1, 2, 3, 4], Read(first));

        await service.GetApprovedImageAsync("a", CancellationToken.None);

        Assert.Equal(2, reads);
        store.Verify(s => s.OpenReadAsync(approved.StorageObjectPath, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private static StickerDocument Approved(string id)
    {
        var document = StickerDocument.CreatePending(id, 40.4, -3.7, "stickers/" + id + "/a.jpg", "image/jpeg", 4, DateTime.UtcNow);
        document.Status = StickerStatus.Approved;

        return document;
    }

    private static byte[] Read(StickerImageContent content)
    {
        using var buffer = new MemoryStream();
        content.Content.CopyTo(buffer);

        return buffer.ToArray();
    }
}
