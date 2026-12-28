namespace Canallas.Api.Infrastructure.Repositories;

public enum MapCursorDecisionKind
{
    None,
    LastIncludedMatch,
    ScanFrontier,
}

public readonly record struct MapCursorDecision(MapCursorDecisionKind Kind);

public static class MapQueryScan
{
    public const int MaxPagesPerRequest = 4;

    public static MapCursorDecision Decide(int matchedCount, int pageSize, int pagesRead, bool lastPageFilledLimit)
    {
        if (matchedCount > pageSize)
        {
            return new MapCursorDecision(MapCursorDecisionKind.LastIncludedMatch);
        }

        if (pagesRead >= MaxPagesPerRequest && lastPageFilledLimit)
        {
            return new MapCursorDecision(MapCursorDecisionKind.ScanFrontier);
        }

        return new MapCursorDecision(MapCursorDecisionKind.None);
    }
}
