namespace Canallas.Api.Configuration;

public static class ConfigurationValidationExtensions
{
    public static IServiceCollection AddCanallasOptions(this IServiceCollection services)
    {
        services.AddOptions<FirebaseOptions>()
            .BindConfiguration(FirebaseOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RecaptchaOptions>()
            .BindConfiguration(RecaptchaOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<CorsOptions>()
            .BindConfiguration(CorsOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<UploadOptions>()
            .BindConfiguration(UploadOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                options => options.MaxMultipartRequestBytes >= options.MaxImageBytes,
                "Upload:MaxMultipartRequestBytes must be greater than or equal to Upload:MaxImageBytes.")
            .ValidateOnStart();

        services.AddOptions<RateLimitOptions>()
            .BindConfiguration(RateLimitOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<PublicCacheOptions>()
            .BindConfiguration(PublicCacheOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<HostingOptions>()
            .BindConfiguration(HostingOptions.SectionName)
            .Validate<IHostEnvironment>(
                (options, environment) =>
                    !environment.IsProduction() || !string.IsNullOrWhiteSpace(options.OriginVerifySecret),
                $"{HostingOptions.SectionName}:{nameof(HostingOptions.OriginVerifySecret)} is required in Production.")
            .ValidateOnStart();

        return services;
    }
}