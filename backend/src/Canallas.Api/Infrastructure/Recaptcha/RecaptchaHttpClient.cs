using System.Net.Http.Headers;

namespace Canallas.Api.Infrastructure.Recaptcha;

public sealed class RecaptchaHttpClient
{
    private static readonly Uri SiteVerifyEndpoint = new("https://www.google.com/recaptcha/api/siteverify");

    private readonly HttpClient _httpClient;

    public RecaptchaHttpClient(HttpClient httpClient)
    {
        _httpClient = httpClient;

        _httpClient.Timeout = TimeSpan.FromSeconds(5);

        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<string> VerifyAsync(string secretKey, string responseToken, string? remoteIp, CancellationToken cancellationToken)
    {
        using var body = new FormUrlEncodedContent(BuildForm(secretKey, responseToken, remoteIp));

        using var response = await _httpClient.PostAsync(SiteVerifyEndpoint, body, cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private static IEnumerable<KeyValuePair<string, string>> BuildForm(string secretKey, string responseToken, string? remoteIp)
    {
        yield return new KeyValuePair<string, string>("secret", secretKey);

        yield return new KeyValuePair<string, string>("response", responseToken);

        if (!string.IsNullOrWhiteSpace(remoteIp))
        {
            yield return new KeyValuePair<string, string>("remoteip", remoteIp);
        }
    }
}