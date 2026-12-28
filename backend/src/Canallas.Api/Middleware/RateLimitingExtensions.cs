using System.Threading.RateLimiting;
using Canallas.Api.Configuration;
using Microsoft.Extensions.Options;

namespace Canallas.Api.Middleware;

public static class RateLimitingExtensions
{
    public const string UploadPolicyName = "upload";

    public static IServiceCollection AddCanallasRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.ContentType = "application/problem+json";

                await context.HttpContext.Response.WriteAsJsonAsync(
                    new Microsoft.AspNetCore.Mvc.ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too many requests",
                        Detail = "Rate limit exceeded.",
                        Type = "https://httpstatuses.com/429",
                    },
                    cancellationToken);
            };

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                var rateLimit = httpContext.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;
                var partitionKey = RequestClientIp.GetPartitionKey(httpContext);

                return RateLimitPartition.GetSlidingWindowLimiter(
                    partitionKey,
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = rateLimit.GlobalPermitLimit,
                        Window = TimeSpan.FromSeconds(rateLimit.GlobalWindowSeconds),
                        SegmentsPerWindow = 6,
                        QueueLimit = 0,
                    });
            });

            options.AddPolicy(UploadPolicyName, httpContext =>
            {
                var rateLimit = httpContext.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;

                var partitionKey = RequestClientIp.GetPartitionKey(httpContext);

                return RateLimitPartition.GetSlidingWindowLimiter(
                    partitionKey,
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = rateLimit.UploadPermitLimit,
                        Window = TimeSpan.FromSeconds(rateLimit.UploadWindowSeconds),
                        SegmentsPerWindow = 1,
                        QueueLimit = 0,
                    });
            });
        });

        return services;
    }
}