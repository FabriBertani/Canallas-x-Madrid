using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace Canallas.Api.Middleware;

/// <summary>
/// Registers a private or link-local TCP peer as a known reverse proxy so
/// <see cref="ForwardedHeadersMiddleware"/> can apply one hop of <c>X-Forwarded-For</c>
/// and <c>X-Forwarded-Proto</c> from Render. Public clients are never trusted.
/// </summary>
public static class RenderTrustedProxyMiddleware
{
    public static IApplicationBuilder UseRenderTrustedProxy(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            var options = context.RequestServices.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;
            var remoteIp = context.Connection.RemoteIpAddress;

            if (remoteIp is not null && IsPlatformProxyAddress(remoteIp))
            {
                lock (options.KnownProxies)
                {
                    if (!options.KnownProxies.Contains(remoteIp))
                    {
                        options.KnownProxies.Add(remoteIp);
                    }
                }
            }

            await next(context);
        });
    }

    internal static bool IsPlatformProxyAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return false;
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var bytes = address.GetAddressBytes();
            return bytes[0] == 10
                || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
                || (bytes[0] == 192 && bytes[1] == 168)
                || (bytes[0] == 169 && bytes[1] == 254);
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (address.IsIPv6LinkLocal)
            {
                return true;
            }

            var bytes = address.GetAddressBytes();
            return (bytes[0] & 0xFE) == 0xFC;
        }

        return false;
    }
}
