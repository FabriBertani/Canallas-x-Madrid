using Canallas.Api.BackgroundServices;
using Microsoft.Extensions.Hosting;

namespace Canallas.Api.Tests.BackgroundServices;

public class StickerRejectedPurgeWorkerTests
{
    [Fact]
    public void Worker_is_registered_as_background_service()
    {
        Assert.True(typeof(BackgroundService).IsAssignableFrom(typeof(StickerRejectedPurgeWorker)));
    }
}