using Canallas.Api.Infrastructure.Repositories;
using Canallas.Api.Infrastructure.Storage;
using Canallas.Api.Services.Interfaces;
using FirebaseAdmin.Auth;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Storage.V1;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Canallas.Api.Infrastructure.Firebase;

public static class GoogleCloudServiceCollectionExtensions
{
    public static IServiceCollection AddCanallasGoogleCloudClients(this IServiceCollection services)
    {
        services.TryAddSingleton(sp =>
        {
            var firebaseOptions = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<Configuration.FirebaseOptions>>().Value;

            FirebaseInitializer.GetOrCreate(firebaseOptions);

            return FirebaseAuth.DefaultInstance;
        });

        services.TryAddSingleton(_ =>
        {
            var credential = GoogleCredential.GetApplicationDefault();

            return StorageClient.Create(credential);
        });

        services.TryAddSingleton<IStickerRepository, FirestoreStickerRepository>();
        services.TryAddSingleton<IStickerImageStore, CloudStorageStickerImageStore>();

        return services;
    }

    public const string DefaultFirestoreDatabaseId = "(default)";

    public static string NormalizeDatabaseId(string databaseId) =>
        string.IsNullOrWhiteSpace(databaseId) || databaseId == DefaultFirestoreDatabaseId
            ? DefaultFirestoreDatabaseId
            : databaseId;
}