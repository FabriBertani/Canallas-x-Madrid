using System.Text.Json.Serialization;

namespace Canallas.Api.Contracts;

/// <summary>Administrator queue item; never includes Storage object paths.</summary>
public sealed class AdminStickerResponse
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("latitude")]
    public double Latitude { get; init; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; init; }

    [JsonPropertyName("status")]
    public required string Status { get; init; }

    [JsonPropertyName("createdAtUtc")]
    public DateTime CreatedAtUtc { get; init; }

    [JsonPropertyName("reviewedAtUtc")]
    public DateTime? ReviewedAtUtc { get; init; }

    [JsonPropertyName("reviewedByUid")]
    public string? ReviewedByUid { get; init; }

    [JsonPropertyName("imageAvailable")]
    public bool ImageAvailable { get; init; }

    [JsonPropertyName("imagePath")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ImagePath { get; init; }
}

public sealed class AdminStickerListResponse
{
    [JsonPropertyName("items")]
    public required IReadOnlyList<AdminStickerResponse> Items { get; init; }

    [JsonPropertyName("nextCursor")]
    public string? NextCursor { get; init; }
}