namespace Canallas.Api.Services.Interfaces;

public interface IStickerRejectedPurgeService
{
    Task<int> ProcessDuePurgesAsync(int batchSize, CancellationToken cancellationToken);
}