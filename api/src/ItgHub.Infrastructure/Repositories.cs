using ItgHub.Application;
using ItgHub.Domain;
using Microsoft.EntityFrameworkCore;

namespace ItgHub.Infrastructure;

public class TicketRepository : ITicketRepository
{
    private readonly AppDbContext _db;
    public TicketRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(Ticket ticket, CancellationToken ct) => await _db.Tickets.AddAsync(ticket, ct);

    public Task<Ticket?> GetAsync(Guid id, CancellationToken ct) => _db.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<(IReadOnlyList<Ticket> Items, int Total)> ListAsync(
        string? requesterEmail, TicketStatus? status, int page, int pageSize, CancellationToken ct)
    {
        IQueryable<Ticket> q = _db.Tickets.AsNoTracking();
        if (requesterEmail is not null) q = q.Where(t => t.RequesterEmail == requesterEmail);
        if (status is not null) q = q.Where(t => t.Status == status);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(t => t.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public Task SaveAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}

public class AuditLogRepository : IAuditLogRepository
{
    private readonly AppDbContext _db;
    public AuditLogRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(AuditLog entry, CancellationToken ct) => await _db.AuditLogs.AddAsync(entry, ct);

    public async Task<IReadOnlyList<AuditLog>> LatestAsync(int count, CancellationToken ct)
        => await _db.AuditLogs.AsNoTracking().OrderByDescending(a => a.AtUtc).Take(count).ToListAsync(ct);
}
