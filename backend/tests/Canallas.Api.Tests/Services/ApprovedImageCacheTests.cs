using Canallas.Api.Configuration;
using Canallas.Api.Services;

namespace Canallas.Api.Tests.Services;

public class ApprovedImageCacheTests
{
    [Fact]
    public void Byte_budget_evicts_the_least_recent_image()
    {
        var cache = PublicCacheFactory.ImageCache(new PublicCacheOptions { ImageCacheMaxBytes = 10 });
        var generation = cache.ReadGeneration();

        cache.Store("a", generation, new byte[6], "image/jpeg");
        cache.Store("b", generation, new byte[6], "image/jpeg");

        Assert.Null(cache.TryOpen("a"));

        var kept = cache.TryOpen("b");
        Assert.NotNull(kept);
        Assert.Equal(6, Read(kept).Length);
    }

    [Fact]
    public void Images_that_fit_together_stay_cached()
    {
        var cache = PublicCacheFactory.ImageCache(new PublicCacheOptions { ImageCacheMaxBytes = 20 });
        var generation = cache.ReadGeneration();

        cache.Store("a", generation, [1, 2, 3, 4], "image/jpeg");
        cache.Store("b", generation, [5, 6, 7, 8], "image/png");

        Assert.Equal("image/jpeg", cache.TryOpen("a")!.ContentType);
        Assert.Equal([5, 6, 7, 8], Read(cache.TryOpen("b")!));
    }

    [Fact]
    public void An_image_larger_than_the_budget_is_not_stored()
    {
        var cache = PublicCacheFactory.ImageCache(new PublicCacheOptions { ImageCacheMaxBytes = 8 });
        var generation = cache.ReadGeneration();

        cache.Store("big", generation, new byte[9], "image/jpeg");

        Assert.Null(cache.TryOpen("big"));
    }

    [Fact]
    public void Store_after_invalidation_does_not_write_the_stale_generation()
    {
        var cache = PublicCacheFactory.ImageCache();
        var generation = cache.ReadGeneration();

        cache.Invalidate("a");
        cache.Store("a", generation, [1, 2, 3], "image/jpeg");

        Assert.Null(cache.TryOpen("a"));
    }

    private static byte[] Read(Canallas.Api.Domain.StickerImageContent content)
    {
        using var buffer = new MemoryStream();
        content.Content.CopyTo(buffer);

        return buffer.ToArray();
    }
}
