namespace Canallas.Api.Domain;

public sealed class StickerImageContent : IAsyncDisposable
{
    public required Stream Content { get; init; }

    public required string ContentType { get; init; }

    public async ValueTask DisposeAsync()
    {
        await Content.DisposeAsync();
    }
}