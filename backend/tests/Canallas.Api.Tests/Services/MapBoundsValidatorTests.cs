using Canallas.Api.Errors;
using Canallas.Api.Services;

namespace Canallas.Api.Tests.Services;

public class MapBoundsValidatorTests
{
    [Fact]
    public void ParseAndValidate_accepts_madrid_viewport()
    {
        var bounds = MapBoundsValidator.ParseAndValidate(-3.85, 40.35, -3.55, 40.50);
        Assert.Equal(-3.85, bounds.West, 3);
    }

    [Fact]
    public void ParseAndValidate_rejects_inverted_bounds()
    {
        Assert.Throws<ApiValidationException>(() =>
            MapBoundsValidator.ParseAndValidate(-3.55, 40.50, -3.85, 40.35));
    }
}
