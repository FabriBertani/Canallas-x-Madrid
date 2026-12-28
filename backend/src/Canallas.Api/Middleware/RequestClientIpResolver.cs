using System.Net;
using System.Security.Cryptography;
using System.Text;
using Canallas.Api.Configuration;
using Microsoft.Extensions.Options;

namespace Canallas.Api.Middleware;

public sealed class RequestClientIpResolver
{
    private readonly HostingOptions _hosting;

    public RequestClientIpResolver(IOptions<HostingOptions> hosting)
    {
        _hosting = hosting.Value;
    }

    public IPAddress? GetClientIp(HttpContext context)
    {
        if (ShouldTrustCloudflareClientIp(context)
            && IPAddress.TryParse(context.Request.Headers["CF-Connecting-IP"].FirstOrDefault(), out var cloudflareIp))
        {
            return cloudflareIp;
        }

        // RemoteIpAddress is the socket peer, or the single hop ForwardedHeadersMiddleware
        // accepted from a private platform proxy. X-Forwarded-For is not read here.
        return context.Connection.RemoteIpAddress;
    }

    private bool ShouldTrustCloudflareClientIp(HttpContext context)
    {
        var expectedSecret = _hosting.OriginVerifySecret;
        if (string.IsNullOrEmpty(expectedSecret))
        {
            return false;
        }

        var providedSecret = context.Request.Headers[HostingOptions.OriginVerifyHeaderName].FirstOrDefault();
        return OriginVerifySecretsMatch(providedSecret, expectedSecret);
    }

    private static bool OriginVerifySecretsMatch(string? provided, string expected)
    {
        if (string.IsNullOrEmpty(provided))
        {
            return false;
        }

        var providedBytes = Encoding.UTF8.GetBytes(provided);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);

        return providedBytes.Length == expectedBytes.Length
            && CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }
}
