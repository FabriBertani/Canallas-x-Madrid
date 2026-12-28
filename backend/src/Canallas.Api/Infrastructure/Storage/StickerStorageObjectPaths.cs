using System.Security.Cryptography;

namespace Canallas.Api.Infrastructure.Storage;

public static class StickerStorageObjectPaths
{
    public static string Create(string documentId, string verifiedExtension)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(verifiedExtension);

        var normalizedExtension = verifiedExtension.TrimStart('.');

        var randomId = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

        return $"stickers/{documentId}/{randomId}.{normalizedExtension}";
    }
}