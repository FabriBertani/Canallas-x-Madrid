using Canallas.Api.Configuration;
using Canallas.Api.Infrastructure.Recaptcha;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using RichardSzalay.MockHttp;

namespace Canallas.Api.Tests.Recaptcha;

public class RecaptchaVerifierTests
{
    private static RecaptchaVerifier CreateVerifier(MockHttpMessageHandler handler, RecaptchaOptions? options = null)
    {
        var httpClient = handler.ToHttpClient();
        var recaptchaClient = new RecaptchaHttpClient(httpClient);
        options ??= new RecaptchaOptions
        {
            SecretKey = "test-secret",
            AllowedHostnames = ["localhost"],
            MinimumScore = 0.5,
        };

        return new RecaptchaVerifier(
            recaptchaClient,
            new RecaptchaTokenDeduper(new MemoryCache(new MemoryCacheOptions())),
            Options.Create(options));
    }

    [Fact]
    public async Task VerifyAsync_fails_when_score_below_threshold()
    {
        using var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "https://www.google.com/recaptcha/api/siteverify")
            .Respond("application/json", """{"success":true,"hostname":"localhost","action":"sticker_upload","score":0.1}""");

        var verifier = CreateVerifier(handler);
        var result = await verifier.VerifyAsync("token-a", null, CancellationToken.None);
        Assert.False(result.Success);
        Assert.Equal("score_below_threshold", result.FailureCode);
    }

    [Fact]
    public async Task VerifyAsync_fails_when_action_is_wrong()
    {
        using var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "https://www.google.com/recaptcha/api/siteverify")
            .Respond("application/json", """{"success":true,"hostname":"localhost","action":"login","score":0.9}""");

        var verifier = CreateVerifier(handler);
        var result = await verifier.VerifyAsync("token-b", null, CancellationToken.None);
        Assert.Equal("invalid_action", result.FailureCode);
    }

    [Fact]
    public async Task VerifyAsync_fails_when_hostname_not_allowed()
    {
        using var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "https://www.google.com/recaptcha/api/siteverify")
            .Respond("application/json", """{"success":true,"hostname":"evil.example","action":"sticker_upload","score":0.9}""");

        var verifier = CreateVerifier(handler);
        var result = await verifier.VerifyAsync("token-c", null, CancellationToken.None);
        Assert.Equal("invalid_hostname", result.FailureCode);
    }

    [Fact]
    public async Task VerifyAsync_fails_on_transport_errors()
    {
        using var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "https://www.google.com/recaptcha/api/siteverify")
            .Throw(new HttpRequestException("network"));

        var verifier = CreateVerifier(handler);
        var result = await verifier.VerifyAsync("token-d", null, CancellationToken.None);
        Assert.Equal("transport_error", result.FailureCode);
    }

    [Fact]
    public async Task VerifyAsync_rejects_duplicate_token()
    {
        using var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "https://www.google.com/recaptcha/api/siteverify")
            .Respond("application/json", """{"success":true,"hostname":"localhost","action":"sticker_upload","score":0.9}""");

        var verifier = CreateVerifier(handler);
        Assert.True((await verifier.VerifyAsync("token-e", null, CancellationToken.None)).Success);
        var duplicate = await verifier.VerifyAsync("token-e", null, CancellationToken.None);
        Assert.Equal("reused_token", duplicate.FailureCode);
    }
}
