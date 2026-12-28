using System.Net;
using Canallas.Api.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Canallas.Api.Tests.Middleware;

public class RenderTrustedProxyMiddlewareTests
{
    [Fact]
    public async Task Public_peer_is_not_registered_as_known_proxy()
    {
        var (forwarded, context) = CreateContext(IPAddress.Parse("203.0.113.10"));

        await InvokeAsync(context);

        Assert.Empty(forwarded.KnownProxies);
    }

    [Fact]
    public async Task Private_peer_is_registered_as_known_proxy()
    {
        var peer = IPAddress.Parse("10.0.0.5");
        var (forwarded, context) = CreateContext(peer);

        await InvokeAsync(context);

        Assert.Contains(peer, forwarded.KnownProxies);
    }

    [Fact]
    public async Task Loopback_peer_is_not_registered_as_known_proxy()
    {
        var (forwarded, context) = CreateContext(IPAddress.Loopback);

        await InvokeAsync(context);

        Assert.Empty(forwarded.KnownProxies);
    }

    private static (ForwardedHeadersOptions Forwarded, DefaultHttpContext Context) CreateContext(IPAddress remoteIp)
    {
        var forwarded = new ForwardedHeadersOptions();
        forwarded.KnownProxies.Clear();

        var services = new ServiceCollection();
        services.AddSingleton(Options.Create(forwarded));

        var context = new DefaultHttpContext
        {
            Connection = { RemoteIpAddress = remoteIp },
            RequestServices = services.BuildServiceProvider(),
        };

        return (forwarded, context);
    }

    private static async Task InvokeAsync(HttpContext context)
    {
        var app = new ApplicationBuilder(context.RequestServices);
        app.UseRenderTrustedProxy();
        app.Run(_ => Task.CompletedTask);
        await app.Build().Invoke(context);
    }
}
