namespace Canallas.Api.Services.Interfaces;

public interface IStickerImageCleanupService
{
    Task<ImageCleanupOutcome> CleanupImmediatelyAsync(string stickerId, CancellationToken cancellationToken);

    Task<int> ProcessDueCleanupsAsync(int batchSize, CancellationToken cancellationToken);
}