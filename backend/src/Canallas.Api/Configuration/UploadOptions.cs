using System.ComponentModel.DataAnnotations;

namespace Canallas.Api.Configuration;

public sealed class UploadOptions
{
    public const string SectionName = "Upload";

    /// <summary>Reject when file size is greater than or equal to this value.</summary>
    [Range(1, int.MaxValue)]
    public int MaxImageBytes { get; set; } = 5_000_000;

    [MinLength(1)]
    public string[] AllowedContentTypes { get; set; } =
    [
        "image/jpeg",
        "image/png",
        "image/webp",
    ];

    /// <summary>Whole multipart request limit (image plus non-file fields).</summary>
    [Range(1, int.MaxValue)]
    public int MaxMultipartRequestBytes { get; set; }

    [Range(256, 65_536)]
    public int MaxRecaptchaTokenBytes { get; set; } = 8_192;
}