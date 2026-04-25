namespace SmtYield.Domain;

/// <summary>
/// 站位列舉 — 對應一條 SMT 產線的標準五站。
/// 順序 = 板片實際流經順序，請勿任意調整。
/// </summary>
public enum Station
{
    Loader = 0,    // 上料
    Printer = 1,   // 錫膏印刷
    Mounter = 2,   // 貼片
    Reflow = 3,    // 回焊
    Aoi = 4,       // 自動光學檢測
}

/// <summary>
/// 站位處理結果。
/// </summary>
public enum StationResult
{
    Pass,
    Fail,
}

/// <summary>
/// 一片實體 PCB 板，是整條產線的最小追溯單位。
/// </summary>
public sealed record Board(
    string Id,
    string ProductCode,
    string LineId,
    DateTime StartedAt,
    DateTime? FinishedAt = null);

/// <summary>
/// 板片通過某站位產生的事件。同一個板片會有 5 筆 (Loader→AOI)。
/// </summary>
public sealed record StationEvent(
    long Id,
    string BoardId,
    string LineId,
    Station Station,
    DateTime Timestamp,
    StationResult Result,
    string? DefectCode,
    int CycleTimeMs);

/// <summary>
/// 不良代碼字典常數，避免到處用魔法字串。
/// </summary>
public static class DefectCodes
{
    public const string SolderBall = "SOLDER_BALL";          // 錫珠
    public const string Tombstone = "TOMBSTONE";             // 立碑
    public const string Bridge = "BRIDGE";                   // 橋接
    public const string Insufficient = "INSUFFICIENT";       // 錫量不足
    public const string Misalignment = "MISALIGNMENT";       // 偏移
    public const string MissingComponent = "MISSING_COMPONENT"; // 元件遺失
    public const string LiftedLead = "LIFTED_LEAD";          // 翹腳

    public static IReadOnlyDictionary<string, string> ChineseName { get; } = new Dictionary<string, string>
    {
        [SolderBall] = "錫珠",
        [Tombstone] = "立碑",
        [Bridge] = "橋接",
        [Insufficient] = "錫量不足",
        [Misalignment] = "偏移",
        [MissingComponent] = "元件遺失",
        [LiftedLead] = "翹腳",
    };
}
