using Microsoft.EntityFrameworkCore;
using SmtYield.Domain;

namespace SmtYield.Infrastructure;

public sealed class SmtDbContext : DbContext
{
    public SmtDbContext(DbContextOptions<SmtDbContext> options) : base(options) { }

    public DbSet<StationEventEntity> StationEvents => Set<StationEventEntity>();
    public DbSet<BoardEntity> Boards => Set<BoardEntity>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<StationEventEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.BoardId).HasMaxLength(64).IsRequired();
            e.Property(x => x.LineId).HasMaxLength(32).IsRequired();
            e.Property(x => x.DefectCode).HasMaxLength(64);
            e.HasIndex(x => new { x.LineId, x.Timestamp });
            e.HasIndex(x => x.BoardId);
        });

        b.Entity<BoardEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasMaxLength(64);
            e.Property(x => x.ProductCode).HasMaxLength(64).IsRequired();
            e.Property(x => x.LineId).HasMaxLength(32).IsRequired();
        });
    }
}

/// <summary>
/// EF Core 實體 — 與 Domain Record 分離，避免 Domain 被 EF 汙染。
/// </summary>
public sealed class StationEventEntity
{
    public long Id { get; set; }
    public string BoardId { get; set; } = "";
    public string LineId { get; set; } = "";
    public Station Station { get; set; }
    public DateTime Timestamp { get; set; }
    public StationResult Result { get; set; }
    public string? DefectCode { get; set; }
    public int CycleTimeMs { get; set; }

    public StationEvent ToDomain() =>
        new(Id, BoardId, LineId, Station, Timestamp, Result, DefectCode, CycleTimeMs);

    public static StationEventEntity FromDomain(StationEvent e) => new()
    {
        Id = e.Id,
        BoardId = e.BoardId,
        LineId = e.LineId,
        Station = e.Station,
        Timestamp = e.Timestamp,
        Result = e.Result,
        DefectCode = e.DefectCode,
        CycleTimeMs = e.CycleTimeMs,
    };
}

public sealed class BoardEntity
{
    public string Id { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string LineId { get; set; } = "";
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
}
