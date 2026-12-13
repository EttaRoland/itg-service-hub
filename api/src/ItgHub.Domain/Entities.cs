namespace ItgHub.Domain;

public enum TicketStatus { Open, InProgress, Resolved, Closed }
public enum TicketCategory { Access, Incident, Change, Hardware, Other }
public enum TicketPriority { Low, Medium, High, Critical }

public static class Roles
{
    public const string Requester = "Requester";
    public const string Agent = "Agent";
    public const string Admin = "Admin";
}

public class Ticket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string RequesterEmail { get; set; } = "";
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public TicketCategory Category { get; set; } = TicketCategory.Other;
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    // Filled in by AI triage (all optional: tickets still work if AI is down).
    public string? AiSummary { get; set; }
    public string? SuggestedTeam { get; set; }
    public bool TriagedByAi { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime AtUtc { get; set; } = DateTime.UtcNow;
    public string Actor { get; set; } = "";
    public string Action { get; set; } = "";
    public Guid? TicketId { get; set; }
    public string Details { get; set; } = "";
}
