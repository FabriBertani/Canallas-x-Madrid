namespace Canallas.Api.Domain;

public sealed class ApprovedStickerListing
{
    public required IReadOnlyList<StickerDocument> Documents { get; init; }

    /// <summary>True when more approved stickers exist than the caller was willing to retain.</summary>
    public required bool ExceededCap { get; init; }
}
