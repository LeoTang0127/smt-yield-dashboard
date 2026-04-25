using Microsoft.EntityFrameworkCore;
using SmtYield.Domain;

namespace SmtYield.Infrastructure;

public sealed class EventRepository : IEventRepository
{
    private readonly SmtDbContext _db;

    public EventRepository(SmtDbContext db) => _db = db;

    public async Task AppendAsync(StationEvent evt, CancellationToken ct = default)
    {
        _db.StationEvents.Add(StationEventEntity.FromDomain(evt));
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<StationEvent>> QueryAsync(
        string lineId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var rows = await _db.StationEvents
            .AsNoTracking()
            .Where(x => x.LineId == lineId && x.Timestamp >= from && x.Timestamp < to)
            .OrderBy(x => x.Timestamp)
            .ToListAsync(ct);

        return rows.Select(r => r.ToDomain()).ToList();
    }
}
