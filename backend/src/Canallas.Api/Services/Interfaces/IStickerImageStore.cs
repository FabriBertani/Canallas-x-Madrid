namespace Canallas.Api.Services.Interfaces;

public interface IStickerImageStore
{
    Task UploadAsync(string objectPath, Stream content, string contentType, CancellationToken cancellationToken);

    Task<Domain.StickerImageContent?> OpenReadAsync(string objectPath, CancellationToken cancellationToken);

    /// <summary>Idempotent: missing objects are treated as success.</summary>
    Task DeleteAsync(string objectPath, CancellationToken cancellationToken);
}