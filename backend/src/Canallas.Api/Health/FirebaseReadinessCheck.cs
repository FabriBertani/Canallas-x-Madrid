using Google.Cloud.Firestore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Canallas.Api.Health;

public sealed class FirebaseReadinessCheck(FirestoreDb firestoreDb) : IHealthCheck
{
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(3);
    private readonly FirestoreDb _firestoreDb = firestoreDb;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        timeout.CancelAfter(ProbeTimeout);

        try
        {
            await _firestoreDb.Collection("_canallas_health_probes").Limit(1).GetSnapshotAsync(timeout.Token);

            return HealthCheckResult.Healthy();
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("Readiness probe timed out.");
        }
        catch (Exception)
        {
            return HealthCheckResult.Unhealthy("Dependency check failed.");
        }
    }
}