namespace SmtYield.Domain;

/// <summary>
/// SPC (Statistical Process Control) X-bar / R chart 分析器。
/// </summary>
public static class SpcAnalyzer
{
    // A2 常數表（依 subgroup size 查表）
    // 來源：標準 SPC 常數表
    private static readonly Dictionary<int, double> A2 = new()
    {
        [2] = 1.880, [3] = 1.023, [4] = 0.729, [5] = 0.577,
        [6] = 0.483, [7] = 0.419, [8] = 0.373, [9] = 0.337, [10] = 0.308,
    };

    /// <summary>
    /// 計算 X-bar / R 管制圖。
    /// </summary>
    /// <param name="values">時序資料（例如各分鐘良率）</param>
    /// <param name="subgroupSize">子組大小，預設 5</param>
    public static SpcChart Analyze(IReadOnlyList<double> values, int subgroupSize = 5)
    {
        if (subgroupSize < 2 || subgroupSize > 10)
            throw new ArgumentOutOfRangeException(nameof(subgroupSize), "支援範圍 2-10");

        var subgroups = values
            .Select((v, i) => new { v, i })
            .GroupBy(x => x.i / subgroupSize)
            .Where(g => g.Count() == subgroupSize)
            .Select(g => g.Select(x => x.v).ToArray())
            .ToList();

        if (subgroups.Count == 0)
        {
            return new SpcChart(0, 0, 0, Array.Empty<SpcPoint>());
        }

        var xBars = subgroups.Select(s => s.Average()).ToArray();
        var rs = subgroups.Select(s => s.Max() - s.Min()).ToArray();

        var xBarBar = xBars.Average();
        var rBar = rs.Average();
        var a2 = A2[subgroupSize];

        var ucl = xBarBar + a2 * rBar;
        var lcl = xBarBar - a2 * rBar;

        var points = xBars
            .Select((x, idx) =>
            {
                string? rule = null;
                if (x > ucl) rule = "BEYOND_UCL";
                else if (x < lcl) rule = "BEYOND_LCL";
                return new SpcPoint(idx, x, rule != null, rule);
            })
            .ToArray();

        return new SpcChart(xBarBar, ucl, lcl, points);
    }
}

public sealed record SpcChart(
    double CenterLine,
    double Ucl,
    double Lcl,
    IReadOnlyList<SpcPoint> Points);

public sealed record SpcPoint(
    int Index,
    double Value,
    bool OutOfControl,
    string? Rule);
