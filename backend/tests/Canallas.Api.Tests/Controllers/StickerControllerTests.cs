using Canallas.Api.Domain;
using Canallas.Api.Services;
using Canallas.Api.Services.Interfaces;
using Moq;

namespace Canallas.Api.Tests.Controllers;

public class StickerControllerTests
{
    [Fact]
    public async Task Public_map_query_maps_only_repository_results_to_safe_dtos()
    {
        var approved = StickerDocument.CreatePending("a1", 40.42, -3.70, "hidden/path.jpg", "image/jpeg", 50, DateTime.UtcNow);
        approved.Status = StickerStatus.Approved;

        var repository = new Mock<IStickerRepository>();
        repository.Setup(r => r.ListApprovedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApprovedStickerListing
            {
                Documents = [approved],
                ExceededCap = false,
            });

        var service = new StickerQueryService(repository.Object, PublicCacheFactory.PinCache(repository.Object));
        var response = await service.GetApprovedInBoundsAsync(-4, 40, -3, 41, null, CancellationToken.None);

        Assert.Single(response.Items);
        Assert.Equal("/api/stickers/a1/image", response.Items[0].ImagePath);
        Assert.DoesNotContain(response.Items, item => item.Id.Contains("storage", StringComparison.OrdinalIgnoreCase));
    }
}
