using ItgHub.Domain;

namespace ItgHub.Application;

public record CreateTicketRequest(string Title, string Description);
public record CurrentUser(string Email, string Role)
{
    public bool IsStaff => Role is Roles.Agent or Roles.Admin;
}

/// <summary>Business rules live here, not in controllers or the database code (single responsibility).</summary>
public class TicketService
{
    private readonly ITicketRepository _tickets;
    private readonly IAuditLogRepository _audit;
    private readonly IAiClient _ai;

    public TicketService(ITicketRepository tickets, IAuditLogRepository audit, IAiClient ai)
        => (_tickets, _audit, _ai) = (tickets, audit, ai);

    public async Task<Ticket> CreateAsync(CurrentUser user, CreateTicketRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Title)) throw new ArgumentException("Title is required.");
        if (req.Title.Length > 200) throw new ArgumentException("Title must be 200 characters or fewer.");
        if ((req.Description ?? "").Length > 4000) throw new ArgumentException("Details must be 4000 characters or fewer.");

        var ticket = new Ticket
        {
            Title = req.Title.Trim(),
            Description = (req.Description ?? "").Trim(),
            RequesterEmail = user.Email
        };

        // AI triage is a bonus: if it fails or is slow, the ticket is still created.
        var triage = await _ai.TriageAsync(ticket.Title, ticket.Description, ct);
        if (triage is not null)
        {
            ticket.Category = triage.Category;
            ticket.Priority = triage.Priority;
            ticket.AiSummary = triage.Summary;
            ticket.SuggestedTeam = triage.SuggestedTeam;
            ticket.TriagedByAi = true;
        }

        await _tickets.AddAsync(ticket, ct);
        await _audit.AddAsync(new AuditLog
        {
            Actor = user.Email, Action = "ticket.created", TicketId = ticket.Id,
            Details = $"category={ticket.Category}, priority={ticket.Priority}, ai={ticket.TriagedByAi}"
        }, ct);
        await _tickets.SaveAsync(ct);
        return ticket;
    }

    public Task<(IReadOnlyList<Ticket> Items, int Total)> ListAsync(CurrentUser user, TicketStatus? status, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        // Requesters only ever see their own tickets.
        return _tickets.ListAsync(user.IsStaff ? null : user.Email, status, page, pageSize, ct);
    }

    public async Task<Ticket?> GetAsync(CurrentUser user, Guid id, CancellationToken ct)
    {
        var ticket = await _tickets.GetAsync(id, ct);
        if (ticket is null) return null;
        return user.IsStaff || ticket.RequesterEmail == user.Email ? ticket : null;
    }

    public async Task<Ticket?> ChangeStatusAsync(CurrentUser user, Guid id, TicketStatus status, CancellationToken ct)
    {
        if (!user.IsStaff) throw new UnauthorizedAccessException("Only agents and admins can change status.");
        var ticket = await _tickets.GetAsync(id, ct);
        if (ticket is null) return null;

        var old = ticket.Status;
        ticket.Status = status;
        ticket.UpdatedAtUtc = DateTime.UtcNow;
        await _audit.AddAsync(new AuditLog
        {
            Actor = user.Email, Action = "ticket.status_changed", TicketId = id, Details = $"{old} -> {status}"
        }, ct);
        await _tickets.SaveAsync(ct);
        return ticket;
    }

    public Task<ChatAnswer> ChatAsync(string message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message)) throw new ArgumentException("Message is required.");
        return _ai.ChatAsync(message.Trim(), ct);
    }

    public Task<IReadOnlyList<AuditLog>> AuditAsync(CancellationToken ct) => _audit.LatestAsync(100, ct);
}
