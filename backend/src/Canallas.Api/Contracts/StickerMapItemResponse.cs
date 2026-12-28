using System.Text.Json.Serialization;

namespace Canallas.Api.Contracts;

/// <summary>Public map marker; never includes Storage paths.</summary>
public sealed class StickerMapItemResponse
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("latitude")]
    public double Latitude { get; init; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; init; }

    [JsonPropertyName("imagePath")]
    public required string ImagePath { get; init; }

    [JsonPropertyName("createdAtUtc")]
    public DateTime CreatedAtUtc { get; init; }
}