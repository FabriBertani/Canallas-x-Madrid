using Canallas.Api.Domain;

namespace Canallas.Api.Tests.Domain;

public class FirestoreValueSerializerTests
{
    [Theory]
    [InlineData(StickerStatus.Pending, "pending")]
    [InlineData(StickerStatus.Approved, "approved")]
    [InlineData(StickerStatus.Rejected, "rejected")]
    [InlineData(StickerStatus.Deleted, "deleted")]
    public void StickerStatus_round_trips_through_lowercase_firestore_values(
        StickerStatus status,
        string expected)
    {
        Assert.Equal(expected, status.ToFirestoreValue());
        Assert.Equal(status, FirestoreValueSerializer.ParseStickerStatus(expected));
    }

    [Theory]
    [InlineData(ImageCleanupStatus.NotRequested, "not_requested")]
    [InlineData(ImageCleanupStatus.Pending, "pending")]
    [InlineData(ImageCleanupStatus.Completed, "completed")]
    public void ImageCleanupStatus_round_trips_through_lowercase_firestore_values(
        ImageCleanupStatus status,
        string expected)
    {
        Assert.Equal(expected, status.ToFirestoreValue());
        Assert.Equal(status, FirestoreValueSerializer.ParseImageCleanupStatus(expected));
    }

    [Fact]
    public void CreatePending_initializes_cleanup_defaults()
    {
        var createdAt = new DateTime(2026, 11, 7, 12, 0, 0, DateTimeKind.Utc);
        var document = StickerDocument.CreatePending(
            id: "abc",
            latitude: 40.4,
            longitude: -3.7,
            storageObjectPath: "stickers/abc/secret.webp",
            contentType: "image/webp",
            sizeBytes: 1024,
            createdAtUtc: createdAt);

        Assert.Equal(StickerStatus.Pending, document.Status);
        Assert.Equal(ImageCleanupStatus.NotRequested, document.ImageCleanupStatus);
        Assert.Equal(0, document.ImageCleanupAttemptCount);
        Assert.Null(document.ImageCleanupNextAttemptAt);
        Assert.Null(document.ImageCleanupLastErrorCode);
        Assert.Equal(createdAt, document.CreatedAt);
    }
}
