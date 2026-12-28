namespace Canallas.Api.Validation;

public sealed class ValidatedStickerImage : IAsyncDisposable
{
    public required MemoryStream Stream { get; init; }

    public required string ContentType { get; init; }

    public required string FileExtension { get; init; }

    public long ByteCount { get; init; }

    public async ValueTask DisposeAsync()
    {
        await Stream.DisposeAsync();
    }
}
