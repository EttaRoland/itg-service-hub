using ItgHub.Domain;

namespace ItgHub.Application;

public record TriageResult(TicketCategory Category, TicketPriority Priority, string Summary, string SuggestedTeam);
public record ChatAnswer(string Answer, IReadOnlyList<ChatSource> Sources, string? Provider = null);
public record ChatSource(string Title, string File);

/// <summary>Talks to the AI service. Swappable: real HTTP client in production, fake in tests.</summary>
public interface IAiClient
{
    Task<TriageResult?> TriageAsync(string title, string description, CancellationToken ct);
    Task<ChatAnswer> ChatAsync(string message, CancellationToken ct);
}

public interface ITicketRepository
{
    Task AddAsync(Ticket ticket, CancellationToken ct);
    Task<Ticket?> GetAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<Ticket> Items, int Total)> ListAsync(string? requesterEmail, TicketStatus? status, int page, int pageSize, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
}

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog entry, CancellationToken ct);
    Task<IReadOnlyList<AuditLog>> LatestAsync(int count, CancellationToken ct);
}
