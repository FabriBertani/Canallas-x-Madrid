namespace Canallas.Api.Services.Interfaces;

public enum ImageCleanupOutcome
{
    Completed,
    ScheduledForRetry,
    NotFound,
}