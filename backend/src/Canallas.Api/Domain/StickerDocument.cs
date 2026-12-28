namespace Canallas.Api.Domain;

/// <summary>
/// Canonical Firestore sticker entity. Not exposed on HTTP responses.
/// </summary>
public sealed class StickerDocument
{
    public required string Id { get; init; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public StickerStatus Status { get; set; }

    /// <summary>Private Cloud Storage object path; server-only.</summary>
    public string StorageObjectPath { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public string? ReviewedByUid { get; set; }

    public ImageCleanupStatus ImageCleanupStatus { get; set; }

    public int ImageCleanupAttemptCount { get; set; }

    public DateTime? ImageCleanupNextAttemptAt { get; set; }

    public string? ImageCleanupLastErrorCode { get; set; }

    public static StickerDocument CreatePending(string id, double latitude, double longitude, string storageObjectPath,
                                                    string contentType, long sizeBytes, DateTime createdAtUtc)
    {
        return new StickerDocument
        {
            Id = id,
            Latitude = latitude,
            Longitude = longitude,
            Status = StickerStatus.Pending,
            StorageObjectPath = storageObjectPath,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            CreatedAt = createdAtUtc,
            ImageCleanupStatus = ImageCleanupStatus.NotRequested,
            ImageCleanupAttemptCount = 0,
            ImageCleanupNextAttemptAt = null,
            ImageCleanupLastErrorCode = null,
        };
    }
}