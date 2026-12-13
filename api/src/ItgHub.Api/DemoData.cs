using ItgHub.Domain;
using ItgHub.Infrastructure;

namespace ItgHub.Api;

/// <summary>Sample tickets so a reviewer sees a lively app on first visit. Only runs when APP_MODE=demo and the table is empty.</summary>
public static class DemoData
{
    public static void Seed(AppDbContext db)
    {
        if (db.Tickets.Any()) return;

        const string alice = "alice.requester@itg.local";
        var now = DateTime.UtcNow;
        Ticket T(string title, string desc, string who, TicketStatus st, TicketCategory cat, TicketPriority pr, string summary, string team, int hoursAgo) => new()
        {
            Title = title, Description = desc, RequesterEmail = who, Status = st, Category = cat, Priority = pr,
            AiSummary = summary, SuggestedTeam = team, TriagedByAi = true,
            CreatedAtUtc = now.AddHours(-hoursAgo), UpdatedAtUtc = now.AddHours(-hoursAgo)
        };

        var tickets = new[]
        {
            T("Cannot sign in to the VPN", "Error after the latest update. I cannot work remotely.", alice, TicketStatus.Open,
              TicketCategory.Incident, TicketPriority.High, "User blocked from VPN after an update.", "Infrastructure", 3),
            T("Request access to the payroll system", "Starting in Finance next week. Manager: Jordan Lee.", alice, TicketStatus.InProgress,
              TicketCategory.Access, TicketPriority.Medium, "New Finance starter needs payroll access.", "Security", 26),
            T("Replacement laptop charger", "Charger stopped working.", alice, TicketStatus.Resolved,
              TicketCategory.Hardware, TicketPriority.Low, "Broken laptop charger needs replacing.", "Service Desk", 70),
            T("Email is down for everyone", "Nobody in the Lyon office can send or receive email.", "omar.requester@itg.local", TicketStatus.Open,
              TicketCategory.Incident, TicketPriority.Critical, "Office-wide email outage.", "Infrastructure", 1),
            T("Install design software on shared PC", "Needed for the marketing team.", "priya.requester@itg.local", TicketStatus.Open,
              TicketCategory.Change, TicketPriority.Low, "Install design software on a shared PC.", "Applications", 48),
            T("Second monitor for new hire", "Please add a second monitor to desk 14.", "omar.requester@itg.local", TicketStatus.Closed,
              TicketCategory.Hardware, TicketPriority.Low, "Second monitor requested for a new hire.", "Service Desk", 120),
        };
        db.Tickets.AddRange(tickets);
        db.AuditLogs.AddRange(tickets.Select(t => new AuditLog
        {
            Actor = t.RequesterEmail, Action = "ticket.created", TicketId = t.Id, AtUtc = t.CreatedAtUtc,
            Details = $"category={t.Category}, priority={t.Priority}, ai=True"
        }));
        db.SaveChanges();
    }
}
