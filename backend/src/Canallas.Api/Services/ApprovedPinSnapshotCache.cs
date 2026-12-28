using Canallas.Api.Configuration;
using Canallas.Api.Domain;
using Canallas.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace Canallas.Api.Services;

public enum PinSnapshotDisposition
{
    Ready,
    ExceededCap,
    Superseded,
}

public sealed class PinSnapshotRead
{
    public required PinSnapshotDisposition Disposition { get; init; }

    public IReadOnlyList<ApprovedPin> Pins { get; init; } = [];

    public static PinSnapshotRead Ready(IReadOnlyList<ApprovedPin> pins) =>
        new() { Disposition = PinSnapshotDisposition.Ready, Pins = pins };

    public static PinSnapshotRead Exceeded() =>
        new() { Disposition = PinSnapshotDisposition.ExceededCap };

    public static PinSnapshotRead Superseded() =>
        new() { Disposition = PinSnapshotDisposition.Superseded };
}

public sealed class ApprovedPinSnapshotCache : IDisposable
{
    private readonly IStickerRepository _repository;
    private readonly PublicCacheOptions _options;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _refresh = new(1, 1);
    private Snapshot? _current;
    private long _epoch;

    public ApprovedPinSnapshotCache(IStickerRepository repository, IOptions<PublicCacheOptions> options, TimeProvider? timeProvider = null)
    {
        _repository = repository;
        _options = options.Value;
        _time = timeProvider ?? TimeProvider.System;
    }

    public void Invalidate()
    {
        Interlocked.Increment(ref _epoch);
        Volatile.Write(ref _current, null);
    }

    public async Task<PinSnapshotRead> GetAsync(CancellationToken cancellationToken)
    {
        var fresh = ReadFresh();

        if (fresh is not null)
        {
            return ToRead(fresh);
        }

        await _refresh.WaitAsync(cancellationToken);

        try
        {
            fresh = ReadFresh();

            if (fresh is not null)
            {
                return ToRead(fresh);
            }

            var epoch = Volatile.Read(ref _epoch);
            var listing = await _repository.ListApprovedAsync(_options.MaxApprovedPins, cancellationToken);

            if (Volatile.Read(ref _epoch) != epoch)
            {
                return PinSnapshotRead.Superseded();
            }

            Snapshot published;

            if (listing.ExceededCap)
            {
                published = new Snapshot
                {
                    Epoch = epoch,
                    ExpiresAtUtc = ExpiresAt(),
                    ExceededCap = true,
                    Pins = [],
                };
            }
            else
            {
                var pins = listing.Documents.Select(ToPin).ToArray();
                Array.Sort(pins, static (left, right) => ApprovedPinPage.Compare(left, right));
                published = new Snapshot
                {
                    Epoch = epoch,
                    ExpiresAtUtc = ExpiresAt(),
                    ExceededCap = false,
                    Pins = pins,
                };
            }

            Volatile.Write(ref _current, published);

            if (Volatile.Read(ref _epoch) != epoch)
            {
                if (ReferenceEquals(Volatile.Read(ref _current), published))
                {
                    Volatile.Write(ref _current, null);
                }

                return PinSnapshotRead.Superseded();
            }

            return ToRead(published);
        }
        finally
        {
            _refresh.Release();
        }
    }

    public void Dispose() => _refresh.Dispose();

    private Snapshot? ReadFresh()
    {
        var current = Volatile.Read(ref _current);

        if (current is not null
            && current.Epoch == Volatile.Read(ref _epoch)
            && current.ExpiresAtUtc > _time.GetUtcNow())
        {
            return current;
        }

        return null;
    }

    private DateTimeOffset ExpiresAt() => _time.GetUtcNow().AddSeconds(_options.PinSnapshotTtlSeconds);

    private static PinSnapshotRead ToRead(Snapshot snapshot) =>
        snapshot.ExceededCap ? PinSnapshotRead.Exceeded() : PinSnapshotRead.Ready(snapshot.Pins);

    private static ApprovedPin ToPin(StickerDocument document) =>
        new(document.Id, document.Latitude, document.Longitude, document.CreatedAt);

    private sealed class Snapshot
    {
        public required long Epoch { get; init; }

        public required DateTimeOffset ExpiresAtUtc { get; init; }

        public required bool ExceededCap { get; init; }

        public required IReadOnlyList<ApprovedPin> Pins { get; init; }
    }
}
