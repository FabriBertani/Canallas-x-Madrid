namespace Canallas.Api.Domain;

public static class FirestoreValueSerializer
{
    public static string ToFirestoreValue(this StickerStatus status) =>
        status switch
        {
            StickerStatus.Pending => "pending",
            StickerStatus.Approved => "approved",
            StickerStatus.Rejected => "rejected",
            StickerStatus.Deleted => "deleted",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
        };

    public static StickerStatus ParseStickerStatus(string value) =>
        value switch
        {
            "pending" => StickerStatus.Pending,
            "approved" => StickerStatus.Approved,
            "rejected" => StickerStatus.Rejected,
            "deleted" => StickerStatus.Deleted,
            _ => throw new ArgumentException($"Unknown sticker status value '{value}'.", nameof(value)),
        };

    public static string ToFirestoreValue(this ImageCleanupStatus status) =>
        status switch
        {
            ImageCleanupStatus.NotRequested => "not_requested",
            ImageCleanupStatus.Pending => "pending",
            ImageCleanupStatus.Completed => "completed",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
        };

    public static ImageCleanupStatus ParseImageCleanupStatus(string value) =>
        value switch
        {
            "not_requested" => ImageCleanupStatus.NotRequested,
            "pending" => ImageCleanupStatus.Pending,
            "completed" => ImageCleanupStatus.Completed,
            _ => throw new ArgumentException($"Unknown image cleanup status value '{value}'.", nameof(value)),
        };
}