using SmtYield.Domain;

namespace SmtYield.Api;

public static class YieldEndpoints
{
    public static void MapYieldEndpoints(this WebApplication app)
    {
        var grp = app.MapGroup("/api").WithOpenApi();

        // 即時良率
        grp.MapGet("/yield/current", async (
            string lineId,
            int windowMinutes,
            IEventRepository repo) =>
        {
            lineId = string.IsNullOrWhiteSpace(lineId) ? "LINE-A" : lineId;
            windowMinutes = windowMinutes <= 0 ? 10 : windowMinutes;

            var to = DateTime.UtcNow;
            var from = to.AddMinutes(-windowMinutes);

            var events = await repo.QueryAsync(lineId, from, to);
            var byStation = YieldCalculator.CalculateByStation(events);
            var fpyByStation = byStation.ToDictionary(kv => kv.Key, kv => kv.Value.Yield);
            var rty = YieldCalculator.CalculateRty(fpyByStation);

            // 以板片計：boardId distinct
            var boardGroups = events.GroupBy(e => e.BoardId);
            int totalBoards = boardGroups.Count();
            int passBoards = boardGroups.Count(g => g.All(e => e.Result == StationResult.Pass));

            return Results.Ok(new YieldSnapshot(
                LineId: lineId,
                Timestamp: DateTime.UtcNow,
                WindowMinutes: windowMinutes,
                TotalBoards: totalBoards,
                PassBoards: passBoards,
                FailBoards: totalBoards - passBoards,
                YieldRate: rty,
                ByStation: byStation));
        })
        .WithName("GetCurrentYield")
        .WithSummary("取得整線即時良率（依滾動視窗）");

        // 不良 Top-N
        grp.MapGet("/defects/top", async (
            string lineId,
            DateTime from,
            DateTime? to,
            int? n,
            IEventRepository repo) =>
        {
            var toTime = to ?? DateTime.UtcNow;
            var topN = n ?? 10;
            var events = await repo.QueryAsync(lineId, from, toTime);
            var pareto = ParetoAnalyzer.TopN(events, topN);
            return Results.Ok(pareto);
        })
        .WithName("GetTopDefects")
        .WithSummary("不良 Top-N (Pareto 分析)");

        // SPC X-bar / R 圖
        grp.MapGet("/spc/xbar-r", async (
            string lineId,
            DateTime from,
            int? subgroupSize,
            IEventRepository repo) =>
        {
            var to = DateTime.UtcNow;
            var events = await repo.QueryAsync(lineId, from, to);

            // 把事件依分鐘分桶，計算每分鐘良率
            var values = events
                .GroupBy(e => new DateTime(e.Timestamp.Year, e.Timestamp.Month, e.Timestamp.Day,
                                           e.Timestamp.Hour, e.Timestamp.Minute, 0, DateTimeKind.Utc))
                .OrderBy(g => g.Key)
                .Select(g => YieldCalculator.CalculateFpy(g))
                .ToList();

            var chart = SpcAnalyzer.Analyze(values, subgroupSize ?? 5);
            return Results.Ok(chart);
        })
        .WithName("GetSpcChart")
        .WithSummary("X-bar / R 管制圖");

        // 健康檢查
        grp.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
    }
}
