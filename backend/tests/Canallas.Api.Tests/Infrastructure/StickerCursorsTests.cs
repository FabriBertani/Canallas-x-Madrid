using Canallas.Api.Infrastructure.Repositories;

namespace Canallas.Api.Tests.Infrastructure;

public class StickerCursorsTests
{
    [Fact]
    public void Map_cursor_round_trip_preserves_ordering_fields()
    {
        var encoded = StickerCursors.EncodeMapCursor(40.42, -3.71, "doc-9");
        var decoded = StickerCursors.DecodeMapCursor(encoded);
        Assert.Equal(40.42, decoded.Latitude, 5);
        Assert.Equal(-3.71, decoded.Longitude, 5);
        Assert.Equal("doc-9", decoded.Id);
    }

    [Fact]
    public void Admin_cursor_round_trip_preserves_created_at_and_id()
    {
        var createdAt = new DateTime(2026, 11, 7, 10, 15, 0, DateTimeKind.Utc);
        var encoded = StickerCursors.EncodeAdminCursor(createdAt, "doc-1");
        var decoded = StickerCursors.DecodeAdminCursor(encoded);
        var parsed = StickerCursors.ParseAdminCreatedAt(decoded);
        Assert.Equal(createdAt, parsed);
        Assert.Equal("doc-1", decoded.Id);
    }
}
