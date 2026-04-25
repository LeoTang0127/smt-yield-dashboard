namespace SmtYield.Domain;

/// <summary>
/// 良率計算器 — 純函式，無狀態，方便單元測試。
/// </summary>
public static class YieldCalculator
{
    /// <summary>
    /// 計算單一站位的 First Pass Yield (FPY)。
    /// </summary>
    /// <returns>0.0 - 1.0；若沒有任何資料回傳 1.0。</returns>
    public static double CalculateFpy(IEnumerable<StationEvent> events)
    {
        var list = events.ToList();
        if (list.Count == 0) return 1.0;

        var passCount = list.Count(e => e.Result == StationResult.Pass);
        return (double)passCount / list.Count;
    }

    /// <summary>
    /// 計算整線 Rolled Throughput Yield (RTY) = 各站 FPY 的乘積。
    /// </summary>
    public static double CalculateRty(IReadOnlyDictionary<Station, double> fpyByStation)
    {
        if (fpyByStation.Count == 0) return 1.0;
        return fpyByStation.Values.Aggregate(1.0, (acc, x) => acc * x);
    }

    /// <summary>
    /// 把事件依站位分組，計算每站 FPY。
    /// </summary>
    public static Dictionary<Station, StationStats> CalculateByStation(
        IEnumerable<StationEvent> events)
    {
        return events
            .GroupBy(e => e.Station)
            .ToDictionary(
                g => g.Key,
                g => new StationStats(
                    Station: g.Key,
                    Throughput: g.Count(),
                    PassCount: g.Count(e => e.Result == StationResult.Pass),
                    Yield: CalculateFpy(g)));
    }
}

public sealed record StationStats(
    Station Station,
    int Throughput,
    int PassCount,
    double Yield);

public sealed record YieldSnapshot(
    string LineId,
    DateTime Timestamp,
    int WindowMinutes,
    int TotalBoards,
    int PassBoards,
    int FailBoards,
    double YieldRate,
    Dictionary<Station, StationStats> ByStation);
