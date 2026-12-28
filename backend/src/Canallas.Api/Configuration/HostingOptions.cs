namespace Canallas.Api.Configuration;

public sealed class HostingOptions
{
    public const string SectionName = "Hosting";

    public const string OriginVerifyHeaderName = "X-Origin-Verify";

    /// <summary>
    /// Shared secret set on Render and injected by a Cloudflare Transform Rule in production.
    /// </summary>
    public string OriginVerifySecret { get; set; } = string.Empty;
}