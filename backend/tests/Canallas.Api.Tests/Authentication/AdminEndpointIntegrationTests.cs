using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Canallas.Api.Authorization;
using Canallas.Api.Domain;
using Canallas.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace Canallas.Api.Tests.Authentication;

public class AdminEndpointIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AdminEndpointIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IStickerRepository>();
                services.RemoveAll<IStickerImageStore>();
                services.RemoveAll<IHostedService>();

                var repository = new Mock<IStickerRepository>();
                repository.Setup(r => r.GetByStatusAsync(
                        It.IsAny<StickerStatus>(),
                        It.IsAny<string?>(),
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new StickerQueryPage { Documents = [], NextCursor = null });
                services.AddSingleton(repository.Object);
                services.AddSingleton(Mock.Of<IStickerImageStore>());

                services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = "Test";
                        options.DefaultChallengeScheme = "Test";
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });

                services.AddAuthorization(options =>
                {
                    options.AddPolicy(AdminAuthorizationExtensions.AdminOnlyPolicy, policy =>
                    {
                        policy.AddAuthenticationSchemes("Test");
                        policy.RequireAuthenticatedUser();
                        policy.RequireAssertion(context =>
                        {
                            var admin = context.User.FindFirst("admin")?.Value;
                            return string.Equals(admin, "true", StringComparison.OrdinalIgnoreCase);
                        });
                    });
                });
            });
        });
    }

    [Fact]
    public async Task Admin_route_returns_401_without_token()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync("/api/admin/stickers");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Public_liveness_does_not_require_authentication()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/health/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Admin_route_returns_403_for_non_admin_token()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "user");
        var response = await client.GetAsync("/api/admin/stickers");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_route_returns_200_for_admin_token()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "admin");
        var response = await client.GetAsync("/api/admin/stickers?status=pending");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var token = Request.Headers.Authorization.ToString().Split(' ').LastOrDefault();
            if (string.IsNullOrWhiteSpace(token))
            {
                return Task.FromResult(AuthenticateResult.Fail("Missing token"));
            }

            var claims = new List<Claim> { new("sub", "test-uid") };
            if (token == "admin")
            {
                claims.Add(new Claim("admin", "true"));
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
