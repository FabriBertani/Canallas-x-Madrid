using System.Text.Json.Serialization;

namespace Canallas.Api.Contracts;

public sealed class StickerMapResponse
{
    [JsonPropertyName("items")]
    public required IReadOnlyList<StickerMapItemResponse> Items { get; init; }

    [JsonPropertyName("nextCursor")]
    public string? NextCursor { get; init; }
}