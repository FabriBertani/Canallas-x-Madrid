using System.Security.Claims;
using Canallas.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Canallas.Api.Tests.Authentication;

public class AdminAuthorizationTests
{
    private static IAuthorizationService CreateAuthorizationService()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthentication();
        services.AddAdminAuthorization();
        return services.BuildServiceProvider().GetRequiredService<IAuthorizationService>();
    }

    [Fact]
    public async Task AdminOnly_policy_requires_admin_claim_true()
    {
        var auth = CreateAuthorizationService();
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim("sub", "uid-1"),
            new Claim("admin", "true"),
        ], authenticationType: "Bearer"));

        var result = await auth.AuthorizeAsync(user, AdminAuthorizationExtensions.AdminOnlyPolicy);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task AdminOnly_policy_fails_for_non_admin_user()
    {
        var auth = CreateAuthorizationService();
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim("sub", "uid-2"),
        ], authenticationType: "Bearer"));

        var result = await auth.AuthorizeAsync(user, AdminAuthorizationExtensions.AdminOnlyPolicy);
        Assert.False(result.Succeeded);
    }
}
