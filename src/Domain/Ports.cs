namespace SmtYield.Domain;

/// <summary>
/// 事件儲存介面（Port）。Infrastructure 層實作。
/// </summary>
public interface IEventRepository
{
    Task AppendAsync(StationEvent evt, CancellationToken ct = default);

    Task<IReadOnlyList<StationEvent>> QueryAsync(
        string lineId,
        DateTime from,
        DateTime to,
        CancellationToken ct = default);
}

/// <summary>
/// 即時推播介面（Port）。Api 層用 SignalR 實作。
/// </summary>
public interface IRealtimePublisher
{
    Task PublishYieldUpdatedAsync(YieldSnapshot snapshot, CancellationToken ct = default);
    Task PublishBoardCompletedAsync(Board board, CancellationToken ct = default);
    Task PublishSpcAlertAsync(SpcAlert alert, CancellationToken ct = default);
}

public sealed record SpcAlert(
    string LineId,
    DateTime Timestamp,
    string Rule,
    string Metric,
    double Value,
    double Limit,
    string Severity);
