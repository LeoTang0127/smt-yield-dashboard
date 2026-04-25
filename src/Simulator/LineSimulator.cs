using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmtYield.Domain;

namespace SmtYield.Simulator;

/// <summary>
/// SMT 產線模擬器 — 持續產生板片事件並寫入 Repository。
/// 預設參數：UPH 360（10 秒/板）、整體良率 ~99%。
/// </summary>
public sealed class LineSimulator : BackgroundService
{
    private readonly IEventRepository _repo;
    private readonly IRealtimePublisher _publisher;
    private readonly ILogger<LineSimulator> _logger;
    private readonly Random _rng = new();

    private const string LineId = "LINE-A";
    private static readonly Station[] Stations =
        { Station.Loader, Station.Printer, Station.Mounter, Station.Reflow, Station.Aoi };

    // 各站位基礎不良率（總和 ≈ 1%）
    private static readonly Dictionary<Station, double> BaseFailRate = new()
    {
        [Station.Loader]  = 0.0001,
        [Station.Printer] = 0.0008,
        [Station.Mounter] = 0.0032,
        [Station.Reflow]  = 0.0016,
        [Station.Aoi]     = 0.0048,
    };

    public LineSimulator(IEventRepository repo, IRealtimePublisher publisher, ILogger<LineSimulator> logger)
    {
        _repo = repo;
        _publisher = publisher;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Line simulator started for {LineId}", LineId);
        long eventId = 1;

        while (!stoppingToken.IsCancellationRequested)
        {
            var boardId = $"PCB-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
            var startedAt = DateTime.UtcNow;
            bool boardFailed = false;

            foreach (var station in Stations)
            {
                if (boardFailed)
                {
                    // 已 fail 的板片仍記錄後續站為 PASS（或可改成跳過）
                    break;
                }

                var failRate = BaseFailRate[station];
                var isFail = _rng.NextDouble() < failRate;
                var defectCode = isFail ? PickDefectCode(station) : null;

                var evt = new StationEvent(
                    Id: eventId++,
                    BoardId: boardId,
                    LineId: LineId,
                    Station: station,
                    Timestamp: DateTime.UtcNow,
                    Result: isFail ? StationResult.Fail : StationResult.Pass,
                    DefectCode: defectCode,
                    CycleTimeMs: 1500 + _rng.Next(-200, 200));

                await _repo.AppendAsync(evt, stoppingToken);

                if (isFail) boardFailed = true;

                // 模擬站間間隔（每站約 1.5 秒）
                await Task.Delay(150, stoppingToken);
            }

            var board = new Board(
                Id: boardId,
                ProductCode: "MB-2026-A1",
                LineId: LineId,
                StartedAt: startedAt,
                FinishedAt: DateTime.UtcNow);

            await _publisher.PublishBoardCompletedAsync(board, stoppingToken);

            // 板片間間隔（每秒一片，UPH 3600）
            await Task.Delay(1000, stoppingToken);
        }
    }

    private string PickDefectCode(Station station) => station switch
    {
        Station.Printer => Random(DefectCodes.Insufficient, DefectCodes.SolderBall),
        Station.Mounter => Random(DefectCodes.Misalignment, DefectCodes.MissingComponent, DefectCodes.Tombstone),
        Station.Reflow  => Random(DefectCodes.SolderBall, DefectCodes.Bridge, DefectCodes.LiftedLead, DefectCodes.Insufficient),
        Station.Aoi     => Random(DefectCodes.Misalignment, DefectCodes.SolderBall),
        _ => DefectCodes.SolderBall,
    };

    private string Random(params string[] options) => options[_rng.Next(options.Length)];
}
