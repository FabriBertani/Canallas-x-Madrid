using Canallas.Api.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace Canallas.Api.Authorization;

public static class AdminAuthorizationExtensions
{
    public const string AdminOnlyPolicy = "AdminOnly";

    public static IServiceCollection AddAdminAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .AddAuthenticationSchemes(FirebaseJwtBearerExtensions.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .Build())
            .AddPolicy(
                AdminOnlyPolicy,
                policy =>
                {
                    policy.AddAuthenticationSchemes(FirebaseJwtBearerExtensions.AuthenticationScheme);

                    policy.RequireAuthenticatedUser();

                    policy.RequireAssertion(context =>
                    {
                        var admin = context.User.FindFirst("admin")?.Value;
                        return string.Equals(admin, "true", StringComparison.OrdinalIgnoreCase);
                    });
                });

        return services;
    }

    public static string? GetFirebaseUid(this HttpContext httpContext) =>
        httpContext.User.FindFirst("sub")?.Value;
}