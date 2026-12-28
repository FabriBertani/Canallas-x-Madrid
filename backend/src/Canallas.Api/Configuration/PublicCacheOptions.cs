using System.ComponentModel.DataAnnotations;

namespace Canallas.Api.Configuration;

public sealed class PublicCacheOptions
{
    public const string SectionName = "PublicCache";

    [Range(1, 86_400)]
    public int PinSnapshotTtlSeconds { get; set; } = 60;

    [Range(1, 1_000_000)]
    public int MaxApprovedPins { get; set; } = 10_000;

    [Range(1, 86_400)]
    public int ImageTtlSeconds { get; set; } = 600;

    [Range(1, 536_870_912)]
    public int ImageCacheMaxBytes { get; set; } = 67_108_864;
}
