using Canallas.Api.Configuration;
using Canallas.Api.Domain;
using Canallas.Api.Errors;
using Canallas.Api.Services;
using Canallas.Api.Services.Interfaces;
using Moq;

namespace Canallas.Api.Tests.Services;

public class ApprovedPinSnapshotCacheTests
{
    [Fact]
    public async Task Second_bounds_read_uses_the_snapshot_until_it_expires_or_is_invalidated()
    {
        var repository = new Mock<IStickerRepository>(MockBehavior.Strict);
        repository.Setup(r => r.ListApprovedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApprovedStickerListing
            {
                Documents =
                [
                    Approved("later", 40.2, -3.5),
                    Approved("earlier", 40.1, -3.6),
                ],
                ExceededCap = false,
            });

        var time = new ManualTimeProvider();
        var cache = PublicCacheFactory.PinCache(repository.Object, time: time);
        var service = new StickerQueryService(repository.Object, cache);

        var first = await service.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);
        var second = await service.GetApprovedInBoundsAsync(-5, 39, -2, 42, null, CancellationToken.None);

        Assert.Equal(["earlier", "later"], first.Items.Select(item => item.Id).ToArray());
        Assert.Equal("/api/stickers/earlier/image", first.Items[0].ImagePath);
        Assert.Equal(second.Items[0].Id, first.Items[0].Id);
        repository.Verify(r => r.ListApprovedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);

        time.UtcNow = time.UtcNow.AddSeconds(60);
        await service.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);
        repository.Verify(r => r.ListApprovedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Exactly(2));

        cache.Invalidate();
        await service.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);
        repository.Verify(r => r.ListApprovedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Fact]
    public async Task Over_the_pin_cap_keeps_using_the_live_bounds_query()
    {
        var repository = new Mock<IStickerRepository>(MockBehavior.Strict);
        repository.Setup(r => r.ListApprovedAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApprovedStickerListing
            {
                Documents = [Approved("ignored", 40.2, -3.7)],
                ExceededCap = true,
            });
        repository.Setup(r => r.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StickerQueryPage
            {
                Documents = [Approved("live", 40.2, -3.7)],
                NextCursor = null,
            });

        var cache = PublicCacheFactory.PinCache(repository.Object, new PublicCacheOptions { MaxApprovedPins = 2 });
        var service = new StickerQueryService(repository.Object, cache);

        var first = await service.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);
        var second = await service.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);

        Assert.Equal("live", first.Items[0].Id);
        Assert.Equal("live", second.Items[0].Id);
        repository.Verify(r => r.ListApprovedAsync(2, It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(r => r.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Refresh_invalidated_in_flight_is_not_published()
    {
        var listed = Approved("listed", 40.2, -3.7);
        var live = Approved("live", 40.2, -3.7);
        var calls = 0;
        ApprovedPinSnapshotCache cache = null!;

        var repository = new Mock<IStickerRepository>(MockBehavior.Strict);
        repository.Setup(r => r.ListApprovedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                calls++;

                if (calls == 1)
                {
                    cache.Invalidate();
                }

                return Task.FromResult(new ApprovedStickerListing
                {
                    Documents = [listed],
                    ExceededCap = false,
                });
            });
        repository.Setup(r => r.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StickerQueryPage { Documents = [live], NextCursor = null });

        cache = PublicCacheFactory.PinCache(repository.Object);
        var service = new StickerQueryService(repository.Object, cache);

        var first = await service.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);
        var second = await service.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);

        Assert.Equal("live", first.Items[0].Id);
        Assert.Equal("listed", second.Items[0].Id);
        Assert.Equal(2, calls);
        repository.Verify(r => r.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Invalid_cursor_is_rejected()
    {
        var repository = new Mock<IStickerRepository>(MockBehavior.Strict);
        repository.Setup(r => r.ListApprovedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApprovedStickerListing
            {
                Documents = [Approved("a", 40.2, -3.7)],
                ExceededCap = false,
            });

        var service = new StickerQueryService(repository.Object, PublicCacheFactory.PinCache(repository.Object));

        await Assert.ThrowsAsync<ApiValidationException>(() =>
            service.GetApprovedInBoundsAsync(-4, 40, -3, 41, "not-a-cursor", CancellationToken.None));
    }

    private static StickerDocument Approved(string id, double latitude, double longitude)
    {
        var document = StickerDocument.CreatePending(id, latitude, longitude, "hidden/" + id, "image/jpeg", 10, DateTime.UnixEpoch);
        document.Status = StickerStatus.Approved;

        return document;
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
