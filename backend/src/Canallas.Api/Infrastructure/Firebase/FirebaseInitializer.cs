using Canallas.Api.Configuration;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;

namespace Canallas.Api.Infrastructure.Firebase;

public static class FirebaseInitializer
{
    public static FirebaseApp GetOrCreate(FirebaseOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(options.ProjectId);

        if (FirebaseApp.DefaultInstance is not null)
        {
            return FirebaseApp.DefaultInstance;
        }

        GoogleCredential credential;

        try
        {
            credential = GoogleCredential.GetApplicationDefault();
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                "Application Default Credentials are not available. Set GOOGLE_APPLICATION_CREDENTIALS or run on an approved GCP/Render identity.",
                exception);
        }

        return FirebaseApp.Create(new AppOptions
        {
            Credential = credential,
            ProjectId = options.ProjectId,
        });
    }
}