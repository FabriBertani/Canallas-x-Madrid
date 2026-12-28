using Canallas.Api.Services.Interfaces;

namespace Canallas.Api.Infrastructure.Recaptcha;

public static class RecaptchaServiceCollectionExtensions
{
    public static IServiceCollection AddCanallasRecaptcha(this IServiceCollection services)
    {
        services.AddMemoryCache();

        services.AddSingleton<RecaptchaTokenDeduper>();

        services.AddHttpClient<RecaptchaHttpClient>();

        services.AddSingleton<IRecaptchaVerifier, RecaptchaVerifier>();

        return services;
    }
}