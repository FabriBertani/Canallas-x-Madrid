using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Canallas.Api.Tests.Middleware;

public class RateLimitingTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public RateLimitingTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Upload_endpoint_returns_429_when_rate_limit_exceeded()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        HttpStatusCode? lastStatus = null;
        for (var i = 0; i < 40; i++)
        {
            using var content = BuildInvalidMultipart();
            var response = await client.PostAsync("/api/stickers", content);
            lastStatus = response.StatusCode;
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                var body = await response.Content.ReadAsStringAsync();
                Assert.Contains("Too many requests", body);
                return;
            }
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, lastStatus);
    }

    [Fact]
    public async Task Public_get_returns_429_when_global_rate_limit_exceeded()
    {
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RateLimit:GlobalPermitLimit"] = "2",
                    ["RateLimit:GlobalWindowSeconds"] = "60",
                });
            });
        });

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        HttpStatusCode? lastStatus = null;
        for (var i = 0; i < 5; i++)
        {
            var response = await client.GetAsync("/api/health/live");
            lastStatus = response.StatusCode;
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                var body = await response.Content.ReadAsStringAsync();
                Assert.Contains("Rate limit exceeded.", body, StringComparison.Ordinal);
                return;
            }
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, lastStatus);
    }

    private static MultipartFormDataContent BuildInvalidMultipart()
    {
        var content = new MultipartFormDataContent();
        content.Add(new StringContent("invalid-token"), "recaptchaToken");
        content.Add(new StringContent("40.4"), "latitude");
        content.Add(new StringContent("-3.7"), "longitude");
        content.Add(new ByteArrayContent([1, 2, 3]), "image", "a.png");
        return content;
    }
}
