namespace Canallas.Api.Domain;

public sealed class StickerQueryPage
{
    public required IReadOnlyList<StickerDocument> Documents { get; init; }

    public string? NextCursor { get; init; }
}