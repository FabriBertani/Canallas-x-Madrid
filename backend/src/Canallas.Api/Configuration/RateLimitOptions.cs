using System.ComponentModel.DataAnnotations;

namespace Canallas.Api.Configuration;

public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimit";

    [Range(1, int.MaxValue)]
    public int UploadPermitLimit { get; set; }

    [Range(1, 86_400)]
    public int UploadWindowSeconds { get; set; }

    [Range(1, int.MaxValue)]
    public int GlobalPermitLimit { get; set; }

    [Range(1, 86_400)]
    public int GlobalWindowSeconds { get; set; }
}