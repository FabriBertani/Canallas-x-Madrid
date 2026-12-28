using System.Text.Json.Serialization;

namespace Canallas.Api.Contracts;

public sealed class AdminModerationActionResponse
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("status")]
    public required string Status { get; init; }

    [JsonPropertyName("imageCleanupStatus")]
    public required string ImageCleanupStatus { get; init; }
}