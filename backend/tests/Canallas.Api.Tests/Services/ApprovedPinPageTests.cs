using Canallas.Api.Domain;
using Canallas.Api.Services;

namespace Canallas.Api.Tests.Services;

public class ApprovedPinPageTests
{
    [Fact]
    public void Slice_returns_a_cursor_after_a_full_page_and_the_remainder_next()
    {
        var pins = Enumerable.Range(0, 251)
            .Select(index => new ApprovedPin($"p{index:0000}", 40.2, -3.7, DateTime.UnixEpoch))
            .ToArray();
        var bounds = new MapBounds(-4, 40, -3, 41);

        var first = ApprovedPinPage.Slice(pins, bounds, null);

        Assert.Equal(ApprovedPinPage.PageSize, first.Items.Count);
        Assert.NotNull(first.NextCursor);
        Assert.Equal("p0249", first.Items[^1].Id);

        var second = ApprovedPinPage.Slice(pins, bounds, first.NextCursor);

        var remainder = Assert.Single(second.Items);
        Assert.Equal("p0250", remainder.Id);
        Assert.Null(second.NextCursor);
    }

    [Fact]
    public void Slice_keeps_only_pins_inside_the_bounds()
    {
        var pins = new[]
        {
            new ApprovedPin("west", 40.2, -3.9, DateTime.UnixEpoch),
            new ApprovedPin("inside", 40.2, -3.5, DateTime.UnixEpoch),
            new ApprovedPin("north", 40.8, -3.5, DateTime.UnixEpoch),
        };

        var page = ApprovedPinPage.Slice(pins, new MapBounds(-3.6, 40.0, -3.4, 40.5), null);

        var match = Assert.Single(page.Items);
        Assert.Equal("inside", match.Id);
        Assert.Null(page.NextCursor);
    }
}
