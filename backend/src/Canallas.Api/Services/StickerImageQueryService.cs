using Canallas.Api.Domain;
using Canallas.Api.Errors;
using Canallas.Api.Services.Interfaces;

namespace Canallas.Api.Services;

public sealed class StickerImageQueryService(IStickerRepository repository, IStickerImageStore imageStore, ApprovedImageCache imageCache)
{
    private readonly IStickerRepository _repository = repository;
    private readonly IStickerImageStore _imageStore = imageStore;
    private readonly ApprovedImageCache _imageCache = imageCache;

    public async Task<StickerImageContent> GetApprovedImageAsync(string id, CancellationToken cancellationToken)
    {
        var cached = _imageCache.TryOpen(id);

        if (cached is not null)
        {
            return cached;
        }

        var generation = _imageCache.ReadGeneration();
        var document = await _repository.GetByIdAsync(id, cancellationToken);

        if (document is null || document.Status != StickerStatus.Approved)
        {
            throw new ApiNotFoundException();
        }

        if (string.IsNullOrWhiteSpace(document.StorageObjectPath))
        {
            throw new ApiNotFoundException();
        }

        var content = await _imageStore.OpenReadAsync(document.StorageObjectPath, cancellationToken)
                        ?? throw new ApiNotFoundException();

        byte[] bytes;
        string contentType;

        await using (content)
        {
            bytes = await ReadAllBytesAsync(content.Content, cancellationToken);
            contentType = content.ContentType;
        }

        _imageCache.Store(id, generation, bytes, contentType);

        return new StickerImageContent
        {
            Content = new MemoryStream(bytes, writable: false),
            ContentType = contentType,
        };
    }

    public async Task<StickerImageContent> GetAdminInspectableImageAsync(string id, CancellationToken cancellationToken)
    {
        var document = await _repository.GetByIdAsync(id, cancellationToken);

        if (document is null || document.Status is StickerStatus.Rejected or StickerStatus.Deleted
            || document.ImageCleanupStatus == ImageCleanupStatus.Completed)
        {
            throw new ApiNotFoundException();
        }

        if (document.Status is not (StickerStatus.Pending or StickerStatus.Approved))
        {
            throw new ApiNotFoundException();
        }

        if (string.IsNullOrWhiteSpace(document.StorageObjectPath))
        {
            throw new ApiNotFoundException();
        }

        var content = await _imageStore.OpenReadAsync(document.StorageObjectPath, cancellationToken)
                        ?? throw new ApiNotFoundException();

        return content;
    }

    private static async Task<byte[]> ReadAllBytesAsync(Stream content, CancellationToken cancellationToken)
    {
        if (content is MemoryStream memory)
        {
            return memory.ToArray();
        }

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        return buffer.ToArray();
    }
}