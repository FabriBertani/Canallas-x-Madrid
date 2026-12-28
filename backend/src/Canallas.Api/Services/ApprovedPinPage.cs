using Canallas.Api.Domain;
using Canallas.Api.Infrastructure.Repositories;

namespace Canallas.Api.Services;

public readonly record struct ApprovedPinPageResult(IReadOnlyList<ApprovedPin> Items, string? NextCursor);

public static class ApprovedPinPage
{
    public const int PageSize = 250;

    public static int Compare(ApprovedPin left, ApprovedPin right) =>
        Compare(left, right.Latitude, right.Longitude, right.Id);

    public static ApprovedPinPageResult Slice(IReadOnlyList<ApprovedPin> pins, MapBounds bounds, string? cursor)
    {
        var start = 0;

        if (!string.IsNullOrWhiteSpace(cursor))
        {
            var payload = StickerCursors.DecodeMapCursor(cursor);
            start = FindFirstAfter(pins, payload.Latitude, payload.Longitude, payload.Id);
        }

        var matches = new List<ApprovedPin>();

        for (var index = start; index < pins.Count; index++)
        {
            var pin = pins[index];

            if (pin.Latitude < bounds.South || pin.Latitude > bounds.North
                || pin.Longitude < bounds.West || pin.Longitude > bounds.East)
            {
                continue;
            }

            if (matches.Count == PageSize)
            {
                var last = matches[^1];

                return new ApprovedPinPageResult(
                    matches,
                    StickerCursors.EncodeMapCursor(last.Latitude, last.Longitude, last.Id));
            }

            matches.Add(pin);
        }

        return new ApprovedPinPageResult(matches, null);
    }

    private static int FindFirstAfter(IReadOnlyList<ApprovedPin> pins, double latitude, double longitude, string id)
    {
        var low = 0;
        var high = pins.Count;

        while (low < high)
        {
            var mid = low + ((high - low) / 2);

            if (Compare(pins[mid], latitude, longitude, id) <= 0)
            {
                low = mid + 1;
            }
            else
            {
                high = mid;
            }
        }

        return low;
    }

    private static int Compare(ApprovedPin pin, double latitude, double longitude, string id)
    {
        var latitudeOrder = pin.Latitude.CompareTo(latitude);

        if (latitudeOrder != 0)
        {
            return latitudeOrder;
        }

        var longitudeOrder = pin.Longitude.CompareTo(longitude);

        if (longitudeOrder != 0)
        {
            return longitudeOrder;
        }

        return string.CompareOrdinal(pin.Id, id);
    }
}
