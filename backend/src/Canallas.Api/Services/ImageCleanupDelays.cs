namespace Canallas.Api.Services;

internal static class ImageCleanupDelays
{
    private static readonly TimeSpan[] Backoff =
    [
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(2),
        TimeSpan.FromMinutes(10),
        TimeSpan.FromHours(1),
        TimeSpan.FromHours(6),
    ];

    public static DateTime ComputeNextAttemptUtc(int attemptCount, DateTime utcNow)
    {
        var index = Math.Clamp(attemptCount, 0, Backoff.Length - 1);

        return utcNow.Add(Backoff[index]);
    }
}