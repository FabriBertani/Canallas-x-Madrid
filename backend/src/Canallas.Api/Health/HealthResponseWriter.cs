using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Canallas.Api.Health;

public static class HealthResponseWriter
{
    private static readonly byte[] HealthyJson = "{\"status\":\"ok\"}"u8.ToArray();
    private static readonly byte[] UnhealthyJson = "{\"status\":\"unavailable\"}"u8.ToArray();

    public static Task WriteMinimalReadiness(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";

        var payload = report.Status == HealthStatus.Healthy ? HealthyJson : UnhealthyJson;

        context.Response.StatusCode = report.Status == HealthStatus.Healthy
            ? StatusCodes.Status200OK
            : StatusCodes.Status503ServiceUnavailable;

        return context.Response.Body.WriteAsync(payload).AsTask();
    }

    public static Task WriteLiveness(HttpContext context)
    {
        context.Response.ContentType = "application/json";

        context.Response.StatusCode = StatusCodes.Status200OK;

        return context.Response.WriteAsync("{\"status\":\"ok\"}");
    }
}