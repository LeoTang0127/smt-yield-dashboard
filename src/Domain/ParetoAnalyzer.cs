namespace SmtYield.Domain;

/// <summary>
/// 不良 Top-N 分析（Pareto 80/20）。
/// </summary>
public static class ParetoAnalyzer
{
    public static IReadOnlyList<DefectStat> TopN(
        IEnumerable<StationEvent> events,
        int n = 10,
        Station? filterStation = null)
    {
        var fails = events
            .Where(e => e.Result == StationResult.Fail && e.DefectCode is not null);

        if (filterStation.HasValue)
            fails = fails.Where(e => e.Station == filterStation.Value);

        var grouped = fails
            .GroupBy(e => e.DefectCode!)
            .Select(g => new
            {
                Code = g.Key,
                Count = g.Count(),
            })
            .OrderByDescending(x => x.Count)
            .Take(n)
            .ToList();

        var total = grouped.Sum(x => x.Count);
        if (total == 0) return Array.Empty<DefectStat>();

        return grouped
            .Select(x => new DefectStat(
                Code: x.Code,
                Name: DefectCodes.ChineseName.GetValueOrDefault(x.Code, x.Code),
                Count: x.Count,
                Ratio: (double)x.Count / total))
            .ToList();
    }
}

public sealed record DefectStat(
    string Code,
    string Name,
    int Count,
    double Ratio);
