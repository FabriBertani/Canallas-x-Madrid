using Canallas.Api.Infrastructure.Repositories;

namespace Canallas.Api.Tests.Infrastructure;

public class MapQueryScanTests
{
    [Fact]
    public void Decide_uses_last_included_match_when_the_result_page_is_full()
    {
        var decision = MapQueryScan.Decide(matchedCount: 251, pageSize: 250, pagesRead: 1, lastPageFilledLimit: true);

        Assert.Equal(MapCursorDecisionKind.LastIncludedMatch, decision.Kind);
    }

    [Fact]
    public void Decide_continues_from_scan_frontier_when_the_page_budget_ends_early()
    {
        var decision = MapQueryScan.Decide(matchedCount: 0, pageSize: 250, pagesRead: 4, lastPageFilledLimit: true);

        Assert.Equal(MapCursorDecisionKind.ScanFrontier, decision.Kind);
    }

    [Fact]
    public void Decide_stops_when_the_last_firestore_page_is_short()
    {
        var decision = MapQueryScan.Decide(matchedCount: 12, pageSize: 250, pagesRead: 4, lastPageFilledLimit: false);

        Assert.Equal(MapCursorDecisionKind.None, decision.Kind);
    }

    [Fact]
    public void Decide_does_not_continue_before_the_page_budget_is_spent()
    {
        var decision = MapQueryScan.Decide(matchedCount: 12, pageSize: 250, pagesRead: 2, lastPageFilledLimit: true);

        Assert.Equal(MapCursorDecisionKind.None, decision.Kind);
    }
}
