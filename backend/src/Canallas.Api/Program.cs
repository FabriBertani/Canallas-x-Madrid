using Canallas.Api.Authentication;
using Canallas.Api.Authorization;
using Canallas.Api.Configuration;
using Canallas.Api.Infrastructure.Firebase;
using Canallas.Api.BackgroundServices;
using Canallas.Api.Infrastructure.Recaptcha;
using Canallas.Api.Middleware;
using Canallas.Api.Services;
using Canallas.Api.Services.Interfaces;
using Canallas.Api.Validation;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddCanallasOptions();

var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>()
    ?? throw new InvalidOperationException($"Configuration section '{CorsOptions.SectionName}' is required.");

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(corsOptions.AllowedOrigins)
            .WithMethods("GET", "POST", "DELETE", "OPTIONS")
            .WithHeaders("Authorization", "Content-Type");
    });
});

builder.Services.AddCanallasGoogleCloudClients();
builder.Services.AddFirebaseJwtBearer();
builder.Services.AddAdminAuthorization();
builder.Services.AddCanallasRecaptcha();
builder.Services.AddCanallasRateLimiting();
builder.Services.AddSingleton<RequestClientIpResolver>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ApprovedPinSnapshotCache>();
builder.Services.AddSingleton<ApprovedImageCache>();

builder.Services.AddSingleton<StickerQueryService>();
builder.Services.AddSingleton<StickerImageQueryService>();
builder.Services.AddSingleton<StickerUploadValidator>();
builder.Services.AddSingleton<StickerUploadService>();
builder.Services.AddSingleton<StickerModerationService>();
builder.Services.AddSingleton<IStickerImageCleanupService, StickerImageCleanupService>();
builder.Services.AddSingleton<IStickerRejectedPurgeService, StickerRejectedPurgeService>();
builder.Services.AddHostedService<StickerImageCleanupWorker>();
builder.Services.AddHostedService<StickerRejectedPurgeWorker>();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    options.KnownIPNetworks.Clear();

    options.KnownProxies.Clear();

    options.ForwardLimit = 1;
});

builder.WebHost.ConfigureKestrel((context, serverOptions) =>
{
    var upload = context.Configuration.GetSection(UploadOptions.SectionName).Get<UploadOptions>();

    if (upload?.MaxMultipartRequestBytes > 0)
    {
        serverOptions.Limits.MaxRequestBodySize = upload.MaxMultipartRequestBytes;
    }
});

builder.Services.AddFirestoreDb(firestoreBuilder =>
{
    var firebaseOptions = builder.Configuration.GetSection(FirebaseOptions.SectionName).Get<FirebaseOptions>()
        ?? throw new InvalidOperationException($"Configuration section '{FirebaseOptions.SectionName}' is required.");

    if (string.IsNullOrWhiteSpace(firebaseOptions.ProjectId))
    {
        throw new InvalidOperationException("Firebase:ProjectId is required.");
    }

    firestoreBuilder.ProjectId = firebaseOptions.ProjectId;
    firestoreBuilder.DatabaseId = GoogleCloudServiceCollectionExtensions.NormalizeDatabaseId(firebaseOptions.DatabaseId);
});

builder.Services.AddHealthChecks()
                .AddCheck<Canallas.Api.Health.FirebaseReadinessCheck>("firebase-readiness", tags: ["ready"]);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
{
    app.UseRenderTrustedProxy();
}

app.UseForwardedHeaders();
app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Expose Program for WebApplicationFactory tests.
public partial class Program;
