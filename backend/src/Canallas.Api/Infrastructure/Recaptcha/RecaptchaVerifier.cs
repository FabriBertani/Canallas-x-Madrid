using System.Text.Json;
using Canallas.Api.Configuration;
using Canallas.Api.Contracts;
using Canallas.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace Canallas.Api.Infrastructure.Recaptcha;

public sealed class RecaptchaVerifier(RecaptchaHttpClient httpClient,
                                      RecaptchaTokenDeduper deduper,
                                      IOptions<RecaptchaOptions> options) : IRecaptchaVerifier
{
    private readonly RecaptchaHttpClient _httpClient = httpClient;
    private readonly RecaptchaTokenDeduper _deduper = deduper;
    private readonly RecaptchaOptions _options = options.Value;

    public async Task<RecaptchaVerificationResult> VerifyAsync(string token, string? remoteIp, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return RecaptchaVerificationResult.Failed("missing_token");
        }

        if (!_deduper.TryMarkUsed(token))
        {
            return RecaptchaVerificationResult.Failed("reused_token");
        }

        try
        {
            var json = await _httpClient.VerifyAsync(_options.SecretKey, token, remoteIp, cancellationToken);

            var payload = JsonSerializer.Deserialize<GoogleRecaptchaSiteVerifyResponse>(json);

            if (payload is null)
            {
                return RecaptchaVerificationResult.Failed("malformed_response");
            }

            if (!payload.Success)
            {
                return RecaptchaVerificationResult.Failed("verification_failed");
            }

            if (string.IsNullOrWhiteSpace(payload.Hostname)
                || !_options.AllowedHostnames.Contains(payload.Hostname, StringComparer.OrdinalIgnoreCase))
            {
                return RecaptchaVerificationResult.Failed("invalid_hostname");
            }

            if (!string.Equals(payload.Action, RecaptchaOptions.ExpectedAction, StringComparison.Ordinal))
            {
                return RecaptchaVerificationResult.Failed("invalid_action");
            }

            if (payload.Score < _options.MinimumScore)
            {
                return RecaptchaVerificationResult.Failed("score_below_threshold");
            }

            return RecaptchaVerificationResult.Succeeded();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return RecaptchaVerificationResult.Failed("transport_error");
        }
    }
}