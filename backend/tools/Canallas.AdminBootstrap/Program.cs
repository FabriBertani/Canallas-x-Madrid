using FirebaseAdmin;
using FirebaseAdmin.Auth;
using Google.Apis.Auth.OAuth2;

if (args.Length < 1 || string.IsNullOrWhiteSpace(args[0]))
{
    Console.Error.WriteLine("Usage: Canallas.AdminBootstrap <firebase-uid>");
    Console.Error.WriteLine("       Canallas.AdminBootstrap remove <firebase-uid>");
    return 1;
}

var remove = string.Equals(args[0], "remove", StringComparison.OrdinalIgnoreCase);
var uid = remove ? args.ElementAtOrDefault(1) : args[0];
if (string.IsNullOrWhiteSpace(uid))
{
    Console.Error.WriteLine("Firebase UID is required.");
    return 1;
}

try
{
    if (FirebaseApp.DefaultInstance is null)
    {
        FirebaseApp.Create(new AppOptions
        {
            Credential = GoogleCredential.GetApplicationDefault(),
        });
    }

    var auth = FirebaseAuth.DefaultInstance;
    var user = await auth.GetUserAsync(uid);

    var claims = new Dictionary<string, object>(user.CustomClaims ?? new Dictionary<string, object>(), StringComparer.Ordinal);
    if (remove)
    {
        claims.Remove("admin");
    }
    else
    {
        claims["admin"] = true;
    }

    await auth.SetCustomUserClaimsAsync(uid, claims);

    if (remove)
    {
        await auth.RevokeRefreshTokensAsync(uid);
    }

    Console.WriteLine(remove
        ? $"Removed admin claim for UID {uid}."
        : $"Granted admin claim for UID {uid}.");
    return 0;
}
catch (Exception exception)
{
    Console.Error.WriteLine("Bootstrap operation failed.");
    Console.Error.WriteLine(exception.Message);
    return 2;
}
