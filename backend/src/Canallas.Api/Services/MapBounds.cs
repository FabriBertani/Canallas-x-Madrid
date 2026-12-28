namespace Canallas.Api.Services;

public readonly record struct MapBounds(double West, double South, double East, double North);

public static class MapBoundsValidator
{
    public static MapBounds ParseAndValidate(double west, double south, double east, double north)
    {
        if (!IsFinite(west, south, east, north))
        {
            throw new Errors.ApiValidationException("Bounds must be finite numbers.");
        }

        if (south is < -90 or > 90 || north is < -90 or > 90)
        {
            throw new Errors.ApiValidationException("Latitude must be between -90 and 90.");
        }

        if (west is < -180 or > 180 || east is < -180 or > 180)
        {
            throw new Errors.ApiValidationException("Longitude must be between -180 and 180.");
        }

        if (south > north || west > east)
        {
            throw new Errors.ApiValidationException("Bounds are inverted or malformed.");
        }

        return new MapBounds(west, south, east, north);
    }

    private static bool IsFinite(double west, double south, double east, double north) =>
        !double.IsNaN(west) && !double.IsInfinity(west) &&
        !double.IsNaN(south) && !double.IsInfinity(south) &&
        !double.IsNaN(east) && !double.IsInfinity(east) &&
        !double.IsNaN(north) && !double.IsInfinity(north);
}