using Canallas.Api.Configuration;
using Canallas.Api.Services;
using Canallas.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace Canallas.Api.Tests;

internal static class PublicCacheFactory
{
    public static ApprovedPinSnapshotCache PinCache(IStickerRepository repository, PublicCacheOptions? options = null, TimeProvider? time = null) =>
        new(repository, Options.Create(options ?? new PublicCacheOptions()), time);

    public static ApprovedImageCache ImageCache(PublicCacheOptions? options = null) =>
        new(Options.Create(options ?? new PublicCacheOptions()));

    public static StickerModerationService Moderation(IStickerRepository repository, IStickerImageCleanupService cleanup,
                                                        ApprovedPinSnapshotCache? pinCache = null,
                                                        ApprovedImageCache? imageCache = null) =>
        new(repository, cleanup, pinCache ?? PinCache(repository), imageCache ?? ImageCache());
}
