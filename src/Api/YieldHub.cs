using Microsoft.AspNetCore.SignalR;
using SmtYield.Domain;

namespace SmtYield.Api;

/// <summary>
/// SignalR Hub — 客戶端可訂閱某條產線，接收即時事件。
/// </summary>
public sealed class YieldHub : Hub
{
    public Task Subscribe(string lineId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"line:{lineId}");

    public Task Unsubscribe(string lineId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"line:{lineId}");
}

/// <summary>
/// SignalR 實作 IRealtimePublisher（Domain 的 Port）。
/// </summary>
public sealed class SignalRPublisher : IRealtimePublisher
{
    private readonly IHubContext<YieldHub> _hub;

    public SignalRPublisher(IHubContext<YieldHub> hub) => _hub = hub;

    public Task PublishYieldUpdatedAsync(YieldSnapshot snapshot, CancellationToken ct = default) =>
        _hub.Clients.Group($"line:{snapshot.LineId}").SendAsync("YieldUpdated", snapshot, ct);

    public Task PublishBoardCompletedAsync(Board board, CancellationToken ct = default) =>
        _hub.Clients.Group($"line:{board.LineId}").SendAsync("BoardCompleted", board, ct);

    public Task PublishSpcAlertAsync(SpcAlert alert, CancellationToken ct = default) =>
        _hub.Clients.Group($"line:{alert.LineId}").SendAsync("SpcAlert", alert, ct);
}
