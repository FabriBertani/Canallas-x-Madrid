using System.IdentityModel.Tokens.Jwt;
using Canallas.Api.Configuration;
using FirebaseAdmin.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Canallas.Api.Authentication;

public static class FirebaseJwtBearerExtensions
{
    public const string AuthenticationScheme = JwtBearerDefaults.AuthenticationScheme;

    public static IServiceCollection AddFirebaseJwtBearer(this IServiceCollection services)
    {
        services.AddHttpClient(nameof(FirebaseSigningKeyCache));
        services.AddSingleton<FirebaseSigningKeyCache>();
        services.AddHostedService<FirebaseSigningKeyRefreshWorker>();

        JwtSecurityTokenHandler.DefaultMapInboundClaims = false;
        JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

        services.AddAuthentication(AuthenticationScheme)
                .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<FirebaseOptions>, FirebaseSigningKeyCache>(ConfigureJwtBearer);

        return services;
    }

    private static void ConfigureJwtBearer(JwtBearerOptions options, IOptions<FirebaseOptions> firebaseOptions, FirebaseSigningKeyCache cache)
    {
        var projectId = firebaseOptions.Value.ProjectId
            ?? throw new InvalidOperationException("Firebase:ProjectId is required.");

        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = $"https://securetoken.google.com/{projectId}",
            ValidAudience = projectId,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            IssuerSigningKeyResolver = (_, _, kid, _) =>
            {
                if (string.IsNullOrEmpty(kid))
                {
                    return [];
                }

                if (!cache.ContainsKey(kid))
                {
                    cache.SignalRefreshFromUnknownKid();
                    return [];
                }

                return cache.GetSigningKeys(kid);
            },
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                if (!FirebaseClaimValidator.ValidateRequiredClaims(context))
                {
                    return;
                }

                if (!FirebaseClaimValidator.HasAdminClaim(context))
                {
                    return;
                }

                var authHeader = context.Request.Headers.Authorization.ToString();

                if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    context.Fail("Administrator token required a bearer value.");

                    return;
                }

                var rawToken = authHeader["Bearer ".Length..].Trim();

                if (string.IsNullOrWhiteSpace(rawToken))
                {
                    context.Fail("Administrator token was empty.");

                    return;
                }

                try
                {
                    var firebaseAuth = context.HttpContext.RequestServices.GetRequiredService<FirebaseAuth>();

                    await firebaseAuth.VerifyIdTokenAsync(rawToken, checkRevoked: true, cancellationToken: context.HttpContext.RequestAborted);
                }
                catch (Exception)
                {
                    context.Fail("Administrator token was revoked or could not be verified.");
                }
            },
        };
    }
}