using System.ComponentModel.DataAnnotations;

namespace Canallas.Api.Configuration;

public sealed class FirebaseOptions
{
    public const string SectionName = "Firebase";

    [Required]
    public string ProjectId { get; set; } = string.Empty;

    [Required]
    public string DatabaseId { get; set; } = string.Empty;

    [Required]
    public string StorageBucket { get; set; } = string.Empty;
}