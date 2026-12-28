using System.Net;

namespace Canallas.Api.Middleware;

public static class RequestClientIp
{
    public static string GetPartitionKey(HttpContext context)
    {
        var ip = GetClientIp(context);

        return ip?.ToString() ?? "unknown";
    }

    public static IPAddress? GetClientIp(HttpContext context)
    {
        var resolver = context.RequestServices.GetRequiredService<RequestClientIpResolver>();

        return resolver.GetClientIp(context);
    }
}