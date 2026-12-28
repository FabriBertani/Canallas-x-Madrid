using Microsoft.Extensions.Caching.Memory;

namespace Canallas.Api.Infrastructure.Recaptcha;

public sealed class RecaptchaTokenDeduper(IMemoryCache cache)
{
    private static readonly TimeSpan TokenTtl = TimeSpan.FromMinutes(2);
    private readonly IMemoryCache _cache = cache;

    public bool TryMarkUsed(string token)
    {
        var cacheKey = $"recaptcha-used::{token}";

        if (_cache.TryGetValue(cacheKey, out _))
        {
            return false;
        }

        _cache.Set(cacheKey, true, TokenTtl);

        return true;
    }
}