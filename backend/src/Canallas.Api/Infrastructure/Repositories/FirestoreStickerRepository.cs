using Canallas.Api.Domain;
using Canallas.Api.Services.Interfaces;
using Google.Cloud.Firestore;

namespace Canallas.Api.Infrastructure.Repositories;

public sealed class FirestoreStickerRepository(FirestoreDb firestore) : IStickerRepository
{
    public const int PublicPageSize = 250;
    public const int AdminPageSize = 50;
    public static readonly TimeSpan ImageCleanupClaimLease = TimeSpan.FromMinutes(2);

    private readonly FirestoreDb _firestore = firestore;

    public async Task CreatePendingAsync(StickerDocument document, CancellationToken cancellationToken)
    {
        var docRef = _firestore.Collection(StickerCollections.Stickers).Document(document.Id);

        await docRef.CreateAsync(FirestoreStickerMapper.ToFirestoreMap(document), cancellationToken: cancellationToken);
    }

    public async Task<StickerDocument?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        var snapshot = await _firestore.Collection(StickerCollections.Stickers).Document(id)
            .GetSnapshotAsync(cancellationToken);

        return snapshot.Exists ? FirestoreStickerMapper.FromSnapshot(snapshot) : null;
    }

    public async Task<StickerQueryPage> GetApprovedInBoundsAsync(double west, double south, double east, double north,
                                                                    string? cursor, CancellationToken cancellationToken)
    {
        ValidateBounds(west, south, east, north);

        var collected = new List<StickerDocument>(PublicPageSize + 1);

        string? pendingCursor = cursor;

        StickerCursors.MapCursorPayload? startAfter = null;

        if (!string.IsNullOrWhiteSpace(pendingCursor))
        {
            startAfter = StickerCursors.DecodeMapCursor(pendingCursor);
        }

        var pagesRead = 0;
        var lastPageFilledLimit = false;
        StickerCursors.MapCursorPayload? scanFrontier = null;
        var firestorePageLimit = PublicPageSize + 5;

        while (collected.Count <= PublicPageSize && pagesRead < MapQueryScan.MaxPagesPerRequest)
        {
            pagesRead++;

            Query query = _firestore.Collection(StickerCollections.Stickers)
                .WhereEqualTo("status", StickerStatus.Approved.ToFirestoreValue())
                .WhereGreaterThanOrEqualTo("latitude", south)
                .WhereLessThanOrEqualTo("latitude", north)
                .OrderBy("latitude")
                .OrderBy("longitude")
                .OrderBy(FieldPath.DocumentId)
                .Limit(firestorePageLimit);

            if (startAfter is not null)
            {
                query = query.StartAfter(startAfter.Latitude, startAfter.Longitude, startAfter.Id);
            }

            var snapshot = await query.GetSnapshotAsync(cancellationToken);

            if (snapshot.Count == 0)
            {
                lastPageFilledLimit = false;
                break;
            }

            lastPageFilledLimit = snapshot.Count >= firestorePageLimit;

            DocumentSnapshot? lastProcessed = null;

            foreach (var document in snapshot.Documents)
            {
                lastProcessed = document;

                var sticker = FirestoreStickerMapper.FromSnapshot(document);

                if (sticker.Longitude < west || sticker.Longitude > east)
                {
                    continue;
                }

                collected.Add(sticker);

                if (collected.Count > PublicPageSize)
                {
                    break;
                }
            }

            if (collected.Count > PublicPageSize || lastProcessed is null || !lastPageFilledLimit)
            {
                break;
            }

            scanFrontier = new StickerCursors.MapCursorPayload(lastProcessed.GetValue<double>("latitude"),
                                                               lastProcessed.GetValue<double>("longitude"),
                                                               lastProcessed.Id);
            startAfter = scanFrontier;
        }

        var decision = MapQueryScan.Decide(collected.Count, PublicPageSize, pagesRead, lastPageFilledLimit);

        IReadOnlyList<StickerDocument> page = collected;
        string? nextCursor = null;

        switch (decision.Kind)
        {
            case MapCursorDecisionKind.LastIncludedMatch:
                var lastIncluded = collected[PublicPageSize - 1];
                page = [.. collected.Take(PublicPageSize)];
                nextCursor = StickerCursors.EncodeMapCursor(lastIncluded.Latitude, lastIncluded.Longitude, lastIncluded.Id);
                break;
            case MapCursorDecisionKind.ScanFrontier when scanFrontier is not null:
                nextCursor = StickerCursors.EncodeMapCursor(scanFrontier.Latitude, scanFrontier.Longitude, scanFrontier.Id);
                break;
        }

        return new StickerQueryPage { Documents = page, NextCursor = nextCursor };
    }

    public async Task<ApprovedStickerListing> ListApprovedAsync(int maxPins, CancellationToken cancellationToken)
    {
        if (maxPins < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxPins));
        }

        const int pageSize = 500;

        var collected = new List<StickerDocument>();
        DocumentSnapshot? pageCursor = null;

        while (collected.Count <= maxPins)
        {
            Query query = _firestore.Collection(StickerCollections.Stickers)
                .WhereEqualTo("status", StickerStatus.Approved.ToFirestoreValue())
                .OrderBy("latitude")
                .OrderBy("longitude")
                .OrderBy(FieldPath.DocumentId)
                .Limit(pageSize);

            if (pageCursor is not null)
            {
                query = query.StartAfter(pageCursor);
            }

            var snapshot = await query.GetSnapshotAsync(cancellationToken);

            if (snapshot.Count == 0)
            {
                break;
            }

            foreach (var document in snapshot.Documents)
            {
                collected.Add(FirestoreStickerMapper.FromSnapshot(document));

                if (collected.Count > maxPins)
                {
                    return new ApprovedStickerListing { Documents = collected, ExceededCap = true };
                }
            }

            if (snapshot.Count < pageSize)
            {
                break;
            }

            pageCursor = snapshot.Documents[snapshot.Count - 1];
        }

        return new ApprovedStickerListing { Documents = collected, ExceededCap = false };
    }

    public async Task<StickerQueryPage> GetByStatusAsync(StickerStatus status, string? cursor, CancellationToken cancellationToken)
    {
        Query query = _firestore.Collection(StickerCollections.Stickers)
            .WhereEqualTo("status", status.ToFirestoreValue())
            .OrderByDescending("createdAt")
            .OrderBy(FieldPath.DocumentId)
            .Limit(AdminPageSize + 1);

        if (!string.IsNullOrWhiteSpace(cursor))
        {
            var payload = StickerCursors.DecodeAdminCursor(cursor);

            var createdAt = StickerCursors.ParseAdminCreatedAt(payload);

            query = query.StartAfter(Timestamp.FromDateTime(createdAt), payload.Id);
        }

        var snapshot = await query.GetSnapshotAsync(cancellationToken);

        var documents = snapshot.Documents.Select(FirestoreStickerMapper.FromSnapshot).ToList();

        string? nextCursor = null;

        if (documents.Count > AdminPageSize)
        {
            documents = [.. documents.Take(AdminPageSize)];

            var last = documents[^1];

            nextCursor = StickerCursors.EncodeAdminCursor(last.CreatedAt, last.Id);
        }

        return new StickerQueryPage { Documents = documents, NextCursor = nextCursor };
    }

    public Task<ModerationTransitionResult> TryApproveAsync(string id, string reviewedByUid, DateTime reviewedAtUtc,
        CancellationToken cancellationToken) =>
            RunModerationTransitionAsync(id, current => current == StickerStatus.Pending, StickerStatus.Approved,
                                         setCleanupPending: false, reviewedByUid, reviewedAtUtc,
                                         cleanupScheduledAtUtc: null, cancellationToken);

    public Task<ModerationTransitionResult> TryRejectAsync(string id, string reviewedByUid, DateTime reviewedAtUtc,
        DateTime cleanupScheduledAtUtc, CancellationToken cancellationToken) =>
            RunModerationTransitionAsync(id, current => current == StickerStatus.Pending, StickerStatus.Rejected,
                                         setCleanupPending: true, reviewedByUid, reviewedAtUtc,
                                         cleanupScheduledAtUtc, cancellationToken);

    public Task<ModerationTransitionResult> TryMarkDeletedAsync(string id, string reviewedByUid, DateTime deletedAtUtc,
        DateTime cleanupScheduledAtUtc, CancellationToken cancellationToken) =>
            RunModerationTransitionAsync(id, current => current is StickerStatus.Pending or StickerStatus.Approved,
                                         StickerStatus.Deleted, setCleanupPending: true, reviewedByUid,
                                         reviewedAtUtc: deletedAtUtc, cleanupScheduledAtUtc, cancellationToken);

    public async Task<IReadOnlyList<StickerDocument>> GetDueCleanupDocumentsAsync(DateTime utcNow, int limit, CancellationToken cancellationToken)
    {
        var utc = utcNow.ToUniversalTime();

        var snapshot = await _firestore.Collection(StickerCollections.Stickers)
            .WhereEqualTo("imageCleanupStatus", ImageCleanupStatus.Pending.ToFirestoreValue())
            .WhereLessThanOrEqualTo("imageCleanupNextAttemptAt", Timestamp.FromDateTime(utc))
            .OrderBy("imageCleanupNextAttemptAt")
            .Limit(limit)
            .GetSnapshotAsync(cancellationToken);

        var claimed = new List<StickerDocument>(snapshot.Count);

        foreach (var document in snapshot.Documents)
        {
            var sticker = await TryClaimDueCleanupAsync(document.Id, utc, cancellationToken);

            if (sticker is not null)
            {
                claimed.Add(sticker);
            }
        }

        return claimed;
    }

    public Task RecordCleanupRetryAsync(string id, int attemptCount, string safeErrorCode, DateTime nextAttemptUtc, CancellationToken cancellationToken)
    {
        var docRef = _firestore.Collection(StickerCollections.Stickers).Document(id);

        return _firestore.RunTransactionAsync(
            async transaction =>
            {
                var snapshot = await transaction.GetSnapshotAsync(docRef);

                if (!snapshot.Exists)
                {
                    return;
                }

                var cleanupStatus = FirestoreValueSerializer.ParseImageCleanupStatus(
                    snapshot.GetValue<string>("imageCleanupStatus"));

                if (cleanupStatus != ImageCleanupStatus.Pending)
                {
                    return;
                }

                transaction.Update(docRef, new Dictionary<string, object>
                {
                    ["imageCleanupStatus"] = ImageCleanupStatus.Pending.ToFirestoreValue(),
                    ["imageCleanupAttemptCount"] = attemptCount,
                    ["imageCleanupLastErrorCode"] = safeErrorCode,
                    ["imageCleanupNextAttemptAt"] = Timestamp.FromDateTime(nextAttemptUtc.ToUniversalTime()),
                });
            },
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<StickerDocument>> GetRejectedDocumentsDueForPurgeAsync(DateTime reviewedBeforeUtc,
        int limit, CancellationToken cancellationToken)
    {
        var threshold = Timestamp.FromDateTime(reviewedBeforeUtc.ToUniversalTime());

        var snapshot = await _firestore.Collection(StickerCollections.Stickers)
            .WhereEqualTo("status", StickerStatus.Rejected.ToFirestoreValue())
            .WhereEqualTo("imageCleanupStatus", ImageCleanupStatus.Completed.ToFirestoreValue())
            .WhereLessThan("reviewedAt", threshold)
            .OrderBy("reviewedAt")
            .Limit(limit)
            .GetSnapshotAsync(cancellationToken);

        return snapshot.Documents.Select(FirestoreStickerMapper.FromSnapshot).ToList();
    }

    public async Task DeleteByIdsAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return;
        }

        var batch = _firestore.StartBatch();

        foreach (var id in ids)
        {
            var docRef = _firestore.Collection(StickerCollections.Stickers).Document(id);
            batch.Delete(docRef);
        }

        await batch.CommitAsync(cancellationToken: cancellationToken);
    }

    public Task MarkCleanupCompletedAsync(string id, CancellationToken cancellationToken)
    {
        var docRef = _firestore.Collection(StickerCollections.Stickers).Document(id);

        return _firestore.RunTransactionAsync(
            async transaction =>
            {
                var snapshot = await transaction.GetSnapshotAsync(docRef);

                if (!snapshot.Exists)
                {
                    return;
                }

                var cleanupStatus = FirestoreValueSerializer.ParseImageCleanupStatus(
                    snapshot.GetValue<string>("imageCleanupStatus"));

                if (cleanupStatus != ImageCleanupStatus.Pending)
                {
                    return;
                }

                transaction.Update(docRef, new Dictionary<string, object>
                {
                    ["imageCleanupStatus"] = ImageCleanupStatus.Completed.ToFirestoreValue(),
                    ["imageCleanupLastErrorCode"] = FieldValue.Delete,
                });
            },
            cancellationToken: cancellationToken);
    }

    private async Task<StickerDocument?> TryClaimDueCleanupAsync(string id, DateTime utcNow, CancellationToken cancellationToken)
    {
        var docRef = _firestore.Collection(StickerCollections.Stickers).Document(id);

        return await _firestore.RunTransactionAsync(
            async transaction =>
            {
                var snapshot = await transaction.GetSnapshotAsync(docRef);

                if (!snapshot.Exists)
                {
                    return null;
                }

                var cleanupStatus = FirestoreValueSerializer.ParseImageCleanupStatus(
                    snapshot.GetValue<string>("imageCleanupStatus"));

                if (cleanupStatus != ImageCleanupStatus.Pending)
                {
                    return null;
                }

                if (!snapshot.ContainsField("imageCleanupNextAttemptAt"))
                {
                    return null;
                }

                var nextAttemptUtc = snapshot.GetValue<Timestamp>("imageCleanupNextAttemptAt").ToDateTime().ToUniversalTime();

                if (nextAttemptUtc > utcNow)
                {
                    return null;
                }

                var leasedUntilUtc = utcNow.Add(ImageCleanupClaimLease);

                transaction.Update(docRef, new Dictionary<string, object>
                {
                    ["imageCleanupNextAttemptAt"] = Timestamp.FromDateTime(leasedUntilUtc),
                });

                var document = FirestoreStickerMapper.FromSnapshot(snapshot);
                document.ImageCleanupNextAttemptAt = leasedUntilUtc;

                return document;
            },
            cancellationToken: cancellationToken);
    }

    private async Task<ModerationTransitionResult> RunModerationTransitionAsync(string id,
                                                                                Func<StickerStatus, bool> canTransitionFrom,
                                                                                StickerStatus targetStatus,
                                                                                bool setCleanupPending,
                                                                                string reviewedByUid,
                                                                                DateTime reviewedAtUtc,
                                                                                DateTime? cleanupScheduledAtUtc,
                                                                                CancellationToken cancellationToken)
    {
        var docRef = _firestore.Collection(StickerCollections.Stickers).Document(id);

        return await _firestore.RunTransactionAsync(
            async transaction =>
            {
                var snapshot = await transaction.GetSnapshotAsync(docRef);

                if (!snapshot.Exists)
                {
                    return ModerationTransitionResult.NotFound;
                }

                var current = FirestoreValueSerializer.ParseStickerStatus(snapshot.GetValue<string>("status"));

                if (!canTransitionFrom(current))
                {
                    return ModerationTransitionResult.Conflict;
                }

                var updates = new Dictionary<string, object>
                {
                    ["status"] = targetStatus.ToFirestoreValue(),
                    ["reviewedAt"] = Timestamp.FromDateTime(reviewedAtUtc.ToUniversalTime()),
                    ["reviewedByUid"] = reviewedByUid,
                };

                if (setCleanupPending)
                {
                    updates["imageCleanupStatus"] = ImageCleanupStatus.Pending.ToFirestoreValue();
                    updates["imageCleanupNextAttemptAt"] = Timestamp.FromDateTime(
                        cleanupScheduledAtUtc!.Value.ToUniversalTime());
                }

                transaction.Update(docRef, updates);

                return ModerationTransitionResult.Success;
            },
            cancellationToken: cancellationToken);
    }

    private static void ValidateBounds(double west, double south, double east, double north)
    {
        if (south > north || west > east)
        {
            throw new ArgumentException("Invalid bounding box.");
        }
    }
}