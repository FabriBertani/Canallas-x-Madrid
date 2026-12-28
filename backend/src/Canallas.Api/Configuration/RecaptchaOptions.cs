using System.ComponentModel.DataAnnotations;

namespace Canallas.Api.Configuration;

public sealed class RecaptchaOptions
{
    public const string SectionName = "Recaptcha";

    public const string ExpectedAction = "sticker_upload";

    [Required]
    public string SecretKey { get; set; } = string.Empty;

    [MinLength(1)]
    public string[] AllowedHostnames { get; set; } = [];

    [Range(0d, 1d)]
    public double MinimumScore { get; set; }
}