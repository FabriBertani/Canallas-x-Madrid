using System.Net;
using Microsoft.AspNetCore.Http;
using Canallas.Api.Configuration;
using Canallas.Api.Middleware;
using Microsoft.Extensions.Options;

namespace Canallas.Api.Tests.Middleware;

public class RequestClientIpResolverTests
{
    [Fact]
    public void Staging_without_origin_secret_ignores_forwarded_headers()
    {
        var resolver = CreateResolver(originVerifySecret: null);
        var context = CreateHttpContext(
            remoteIp: IPAddress.Parse("10.0.0.1"),
            headers: new Dictionary<string, string?>
            {
                ["X-Forwarded-For"] = "203.0.113.10, 10.0.0.1",
                ["CF-Connecting-IP"] = "198.51.100.5",
            });

        var ip = resolver.GetClientIp(context);

        Assert.Equal(IPAddress.Parse("10.0.0.1"), ip);
    }

    [Fact]
    public void Production_without_origin_verify_uses_connection_address()
    {
        var resolver = CreateResolver("long-random-production-secret");
        var context = CreateHttpContext(
            remoteIp: IPAddress.Parse("10.0.0.1"),
            headers: new Dictionary<string, string?>
            {
                ["X-Forwarded-For"] = "203.0.113.20",
                ["CF-Connecting-IP"] = "198.51.100.9",
            });

        var ip = resolver.GetClientIp(context);

        Assert.Equal(IPAddress.Parse("10.0.0.1"), ip);
    }

    [Fact]
    public void Production_with_valid_origin_verify_uses_cf_connecting_ip()
    {
        const string secret = "long-random-production-secret";
        var resolver = CreateResolver(secret);
        var context = CreateHttpContext(
            remoteIp: IPAddress.Parse("10.0.0.1"),
            headers: new Dictionary<string, string?>
            {
                ["X-Forwarded-For"] = "203.0.113.30",
                ["CF-Connecting-IP"] = "198.51.100.12",
                [HostingOptions.OriginVerifyHeaderName] = secret,
            });

        var ip = resolver.GetClientIp(context);

        Assert.Equal(IPAddress.Parse("198.51.100.12"), ip);
    }

    [Fact]
    public void Staging_with_valid_origin_verify_uses_cf_connecting_ip()
    {
        const string secret = "staging-origin-secret";
        var resolver = CreateResolver(secret);
        var context = CreateHttpContext(
            remoteIp: IPAddress.Parse("10.0.0.1"),
            headers: new Dictionary<string, string?>
            {
                ["X-Forwarded-For"] = "203.0.113.50",
                ["CF-Connecting-IP"] = "198.51.100.20",
                [HostingOptions.OriginVerifyHeaderName] = secret,
            });

        var ip = resolver.GetClientIp(context);

        Assert.Equal(IPAddress.Parse("198.51.100.20"), ip);
    }

    [Fact]
    public void Production_with_wrong_origin_verify_uses_connection_address()
    {
        var resolver = CreateResolver("expected-secret");
        var context = CreateHttpContext(
            remoteIp: IPAddress.Parse("10.0.0.1"),
            headers: new Dictionary<string, string?>
            {
                ["X-Forwarded-For"] = "203.0.113.40",
                ["CF-Connecting-IP"] = "198.51.100.15",
                [HostingOptions.OriginVerifyHeaderName] = "wrong-secret",
            });

        var ip = resolver.GetClientIp(context);

        Assert.Equal(IPAddress.Parse("10.0.0.1"), ip);
    }

    [Fact]
    public void Without_forwarded_for_uses_connection_remote_ip()
    {
        var resolver = CreateResolver(null);
        var remote = IPAddress.Parse("10.1.2.3");
        var context = CreateHttpContext(remoteIp: remote, headers: new Dictionary<string, string?>());

        var ip = resolver.GetClientIp(context);

        Assert.Equal(remote, ip);
    }

    private static RequestClientIpResolver CreateResolver(string? originVerifySecret)
    {
        var options = Options.Create(new HostingOptions
        {
            OriginVerifySecret = originVerifySecret ?? string.Empty,
        });

        return new RequestClientIpResolver(options);
    }

    private static DefaultHttpContext CreateHttpContext(
        IPAddress remoteIp,
        IReadOnlyDictionary<string, string?> headers)
    {
        var context = new DefaultHttpContext
        {
            Connection = { RemoteIpAddress = remoteIp },
        };

        foreach (var (name, value) in headers)
        {
            if (value is not null)
            {
                context.Request.Headers[name] = value;
            }
        }

        return context;
    }
}
