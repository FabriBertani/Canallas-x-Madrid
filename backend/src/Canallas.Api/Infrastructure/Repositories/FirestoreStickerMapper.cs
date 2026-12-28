using Canallas.Api.Domain;
using Google.Cloud.Firestore;

namespace Canallas.Api.Infrastructure.Repositories;

internal static class FirestoreStickerMapper
{
    public static Dictionary<string, object> ToFirestoreMap(StickerDocument document)
    {
        var map = new Dictionary<string, object>
        {
            ["latitude"] = document.Latitude,
            ["longitude"] = document.Longitude,
            ["status"] = document.Status.ToFirestoreValue(),
            ["storageObjectPath"] = document.StorageObjectPath,
            ["contentType"] = document.ContentType,
            ["sizeBytes"] = document.SizeBytes,
            ["createdAt"] = Timestamp.FromDateTime(document.CreatedAt.ToUniversalTime()),
            ["imageCleanupStatus"] = document.ImageCleanupStatus.ToFirestoreValue(),
            ["imageCleanupAttemptCount"] = document.ImageCleanupAttemptCount,
        };

        if (document.ReviewedAt is not null)
        {
            map["reviewedAt"] = Timestamp.FromDateTime(document.ReviewedAt.Value.ToUniversalTime());
        }

        if (document.ReviewedByUid is not null)
        {
            map["reviewedByUid"] = document.ReviewedByUid;
        }

        if (document.ImageCleanupNextAttemptAt is not null)
        {
            map["imageCleanupNextAttemptAt"] = Timestamp.FromDateTime(document.ImageCleanupNextAttemptAt.Value.ToUniversalTime());
        }

        if (document.ImageCleanupLastErrorCode is not null)
        {
            map["imageCleanupLastErrorCode"] = document.ImageCleanupLastErrorCode;
        }

        return map;
    }

    public static StickerDocument FromSnapshot(DocumentSnapshot snapshot)
    {
        var createdAt = snapshot.GetValue<Timestamp>("createdAt").ToDateTime().ToUniversalTime();

        var reviewedAt = snapshot.ContainsField("reviewedAt")
            ? snapshot.GetValue<Timestamp>("reviewedAt").ToDateTime().ToUniversalTime()
            : (DateTime?)null;

        var nextAttempt = snapshot.ContainsField("imageCleanupNextAttemptAt")
            ? snapshot.GetValue<Timestamp>("imageCleanupNextAttemptAt").ToDateTime().ToUniversalTime()
            : (DateTime?)null;

        return new StickerDocument
        {
            Id = snapshot.Id,
            Latitude = snapshot.GetValue<double>("latitude"),
            Longitude = snapshot.GetValue<double>("longitude"),
            Status = FirestoreValueSerializer.ParseStickerStatus(snapshot.GetValue<string>("status")),
            StorageObjectPath = snapshot.GetValue<string>("storageObjectPath"),
            ContentType = snapshot.GetValue<string>("contentType"),
            SizeBytes = snapshot.GetValue<long>("sizeBytes"),
            CreatedAt = createdAt,
            ReviewedAt = reviewedAt,
            ReviewedByUid = snapshot.ContainsField("reviewedByUid")
                ? snapshot.GetValue<string>("reviewedByUid")
                : null,
            ImageCleanupStatus = FirestoreValueSerializer.ParseImageCleanupStatus(
                snapshot.GetValue<string>("imageCleanupStatus")),
            ImageCleanupAttemptCount = snapshot.ContainsField("imageCleanupAttemptCount")
                ? (int)snapshot.GetValue<long>("imageCleanupAttemptCount")
                : 0,
            ImageCleanupNextAttemptAt = nextAttempt,
            ImageCleanupLastErrorCode = snapshot.ContainsField("imageCleanupLastErrorCode")
                ? snapshot.GetValue<string>("imageCleanupLastErrorCode")
                : null,
        };
    }
}