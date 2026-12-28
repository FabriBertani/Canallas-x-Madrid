using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Canallas.Api.Infrastructure.Repositories;

public static class StickerCursors
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static string EncodeMapCursor(double latitude, double longitude, string id) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new MapCursorPayload(latitude, longitude, id), JsonOptions)));

    public static MapCursorPayload DecodeMapCursor(string cursor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cursor);

        try
        {
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(cursor));

            var payload = JsonSerializer.Deserialize<MapCursorPayload>(json, JsonOptions)
                ?? throw new FormatException("Cursor payload is empty.");

            if (string.IsNullOrWhiteSpace(payload.Id))
            {
                throw new FormatException("Cursor id is required.");
            }

            return payload;
        }
        catch (Exception exception) when (exception is FormatException or JsonException or ArgumentException)
        {
            throw new FormatException("Invalid map continuation cursor.", exception);
        }
    }

    public static string EncodeAdminCursor(DateTime createdAtUtc, string id) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(
            new AdminCursorPayload(createdAtUtc.ToString("O", CultureInfo.InvariantCulture), id),
            JsonOptions)));

    public static AdminCursorPayload DecodeAdminCursor(string cursor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cursor);
        try
        {
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(cursor));

            var payload = JsonSerializer.Deserialize<AdminCursorPayload>(json, JsonOptions)
                ?? throw new FormatException("Cursor payload is empty.");

            if (string.IsNullOrWhiteSpace(payload.Id) || string.IsNullOrWhiteSpace(payload.CreatedAtUtc))
            {
                throw new FormatException("Cursor fields are incomplete.");
            }

            if (!DateTime.TryParse(payload.CreatedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var createdAt))
            {
                throw new FormatException("Cursor createdAtUtc is invalid.");
            }

            return payload with { CreatedAtUtc = createdAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) };
        }
        catch (Exception exception) when (exception is FormatException or JsonException or ArgumentException)
        {
            throw new FormatException("Invalid admin continuation cursor.", exception);
        }
    }

    public static DateTime ParseAdminCreatedAt(AdminCursorPayload payload) =>
        DateTime.Parse(payload.CreatedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime();

    public sealed record MapCursorPayload(double Latitude, double Longitude, string Id);

    public sealed record AdminCursorPayload(string CreatedAtUtc, string Id);
}