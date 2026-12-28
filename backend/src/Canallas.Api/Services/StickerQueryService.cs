using Canallas.Api.Contracts;
using Canallas.Api.Domain;
using Canallas.Api.Errors;
using Canallas.Api.Services.Interfaces;

namespace Canallas.Api.Services;

public sealed class StickerQueryService(IStickerRepository repository, ApprovedPinSnapshotCache pinCache)
{
    private readonly IStickerRepository _repository = repository;
    private readonly ApprovedPinSnapshotCache _pinCache = pinCache;

    public async Task<StickerMapResponse> GetApprovedInBoundsAsync(double west, double south, double east, double north,
                                                                    string? cursor, CancellationToken cancellationToken)
    {
        var bounds = MapBoundsValidator.ParseAndValidate(west, south, east, north);

        try
        {
            var snapshot = await _pinCache.GetAsync(cancellationToken);

            if (snapshot.Disposition == PinSnapshotDisposition.Ready)
            {
                var page = ApprovedPinPage.Slice(snapshot.Pins, bounds, cursor);

                return ToResponse(page.Items, page.NextCursor);
            }

            var live = await _repository.GetApprovedInBoundsAsync(west, south, east, north, cursor, cancellationToken);

            return ToResponse(live);
        }
        catch (FormatException)
        {
            throw new ApiValidationException("Invalid continuation cursor.");
        }
    }

    private static StickerMapResponse ToResponse(StickerQueryPage page)
    {
        var items = page.Documents
            .Select(document => new StickerMapItemResponse
            {
                Id = document.Id,
                Latitude = document.Latitude,
                Longitude = document.Longitude,
                ImagePath = ImagePath(document.Id),
                CreatedAtUtc = document.CreatedAt,
            })
            .ToList();

        return new StickerMapResponse
        {
            Items = items,
            NextCursor = page.NextCursor,
        };
    }

    private static StickerMapResponse ToResponse(IReadOnlyList<ApprovedPin> items, string? nextCursor) =>
        new()
        {
            Items = items.Select(pin => new StickerMapItemResponse
            {
                Id = pin.Id,
                Latitude = pin.Latitude,
                Longitude = pin.Longitude,
                ImagePath = ImagePath(pin.Id),
                CreatedAtUtc = pin.CreatedAtUtc,
            }).ToList(),
            NextCursor = nextCursor,
        };

    private static string ImagePath(string id) => $"/api/stickers/{id}/image";
}
