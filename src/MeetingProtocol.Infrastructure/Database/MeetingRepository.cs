using MeetingProtocol.Core.Domain;
using MeetingProtocol.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MeetingProtocol.Infrastructure.Database;

public class MeetingRepository : IMeetingRepository
{
    private readonly IDbContextFactory<MeetingProtocolDbContext> _factory;
    public MeetingRepository(IDbContextFactory<MeetingProtocolDbContext> factory) => _factory = factory;

    public async Task AddAsync(Meeting m, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.Meetings.Add(m);
        await db.SaveChangesAsync(ct);
    }

    public async Task<Meeting?> GetAsync(Guid id, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Meetings.AsNoTracking().AsSplitQuery()
            .Include(x => x.Segments).Include(x => x.Topics)
            .Include(x => x.Decisions).Include(x => x.ActionItems).Include(x => x.Logs)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<List<Meeting>> ListAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Meetings.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
    }

    public async Task SaveAsync(Meeting m, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        // Отсоединённые дочерние сущности помечаем как изменённые/новые явно,
        // иначе EF их не сохранит (SaveChanges "в середине" конвейера).
        foreach (var s in m.Segments)
            db.Entry(s).State = s.Id == 0 ? EntityState.Added : EntityState.Modified;

        if (m.Status == MeetingStatus.ProtocolReady)
        {
            db.ProtocolTopics.RemoveRange(db.ProtocolTopics.Where(x => x.MeetingId == m.Id));
            db.ProtocolDecisions.RemoveRange(db.ProtocolDecisions.Where(x => x.MeetingId == m.Id));
            db.ActionItems.RemoveRange(db.ActionItems.Where(x => x.MeetingId == m.Id));
            db.ProtocolTopics.AddRange(m.Topics.Select(x => { x.Id = 0; return x; }));
            db.ProtocolDecisions.AddRange(m.Decisions.Select(x => { x.Id = 0; return x; }));
            db.ActionItems.AddRange(m.ActionItems.Select(x => { x.Id = 0; return x; }));
        }

        var existing = await db.Meetings.FindAsync(new object[] { m.Id }, ct);
        if (existing == null)
        {
            db.Meetings.Attach(m);
            db.Entry(m).State = EntityState.Modified;
        }
        else
        {
            db.Entry(existing).CurrentValues.SetValues(m);
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task LogAsync(Guid id, string stage, string status, string? msg, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.ProcessingLogs.Add(new ProcessingLog { MeetingId = id, Stage = stage, Status = status, Message = msg });
        await db.SaveChangesAsync(ct);
    }
}