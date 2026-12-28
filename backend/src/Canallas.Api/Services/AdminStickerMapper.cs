using Canallas.Api.Contracts;
using Canallas.Api.Domain;

namespace Canallas.Api.Services;

internal static class AdminStickerMapper
{
    public static AdminStickerResponse ToAdminResponse(StickerDocument document)
    {
        var imageAvailable = IsImageInspectable(document);

        return new AdminStickerResponse
        {
            Id = document.Id,
            Latitude = document.Latitude,
            Longitude = document.Longitude,
            Status = document.Status.ToFirestoreValue(),
            CreatedAtUtc = document.CreatedAt,
            ReviewedAtUtc = document.ReviewedAt,
            ReviewedByUid = document.ReviewedByUid,
            ImageAvailable = imageAvailable,
            ImagePath = imageAvailable ? $"/api/admin/stickers/{document.Id}/image" : null,
        };
    }

    public static bool IsImageInspectable(StickerDocument document) =>
        document.Status is StickerStatus.Pending or StickerStatus.Approved &&
        document.ImageCleanupStatus != ImageCleanupStatus.Completed &&
        !string.IsNullOrWhiteSpace(document.StorageObjectPath);
}