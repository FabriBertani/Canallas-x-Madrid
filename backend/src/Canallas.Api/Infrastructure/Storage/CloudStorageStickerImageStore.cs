using Canallas.Api.Configuration;
using Canallas.Api.Domain;
using Canallas.Api.Services.Interfaces;
using Google;
using Google.Cloud.Storage.V1;
using Microsoft.Extensions.Options;

namespace Canallas.Api.Infrastructure.Storage;

public sealed class CloudStorageStickerImageStore : IStickerImageStore
{
    private readonly StorageClient _storageClient;
    private readonly string _bucketName;

    public CloudStorageStickerImageStore(StorageClient storageClient, IOptions<FirebaseOptions> firebaseOptions)
    {
        _storageClient = storageClient;
        _bucketName = firebaseOptions.Value.StorageBucket;

        if (string.IsNullOrWhiteSpace(_bucketName))
        {
            throw new InvalidOperationException("Firebase:StorageBucket is required.");
        }
    }

    public async Task UploadAsync(string objectPath, Stream content, string contentType, CancellationToken cancellationToken)
    {
        await _storageClient.UploadObjectAsync(_bucketName, objectPath, contentType, content, cancellationToken: cancellationToken);
    }

    public async Task<StickerImageContent?> OpenReadAsync(string objectPath, CancellationToken cancellationToken)
    {
        try
        {
            var memory = new MemoryStream();

            await _storageClient.DownloadObjectAsync(_bucketName, objectPath, memory, cancellationToken: cancellationToken);

            memory.Position = 0;

            var metadata = await _storageClient.GetObjectAsync(_bucketName, objectPath, cancellationToken: cancellationToken);

            return new StickerImageContent
            {
                Content = memory,
                ContentType = metadata.ContentType ?? "application/octet-stream",
            };
        }
        catch (GoogleApiException exception) when (exception.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task DeleteAsync(string objectPath, CancellationToken cancellationToken)
    {
        try
        {
            await _storageClient.DeleteObjectAsync(_bucketName, objectPath, cancellationToken: cancellationToken);
        }
        catch (GoogleApiException exception) when (exception.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
        {
            // Idempotent delete.
        }
    }
}