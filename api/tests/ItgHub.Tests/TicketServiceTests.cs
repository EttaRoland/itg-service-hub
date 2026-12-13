using ItgHub.Application;
using ItgHub.Domain;
using Xunit;

namespace ItgHub.Tests;

// ---- Simple in-memory fakes: tests run in milliseconds, no database or AI needed ----
class FakeTickets : ITicketRepository
{
    public List<Ticket> Store = new();
    public Task AddAsync(Ticket t, CancellationToken ct) { Store.Add(t); return Task.CompletedTask; }
    public Task<Ticket?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Store.FirstOrDefault(t => t.Id == id));
    public Task<(IReadOnlyList<Ticket> Items, int Total)> ListAsync(string? email, TicketStatus? status, int page, int size, CancellationToken ct)
    {
        var q = Store.Where(t => email is null || t.RequesterEmail == email).Where(t => status is null || t.Status == status).ToList();
        return Task.FromResult(((IReadOnlyList<Ticket>)q.Skip((page - 1) * size).Take(size).ToList(), q.Count));
    }
    public Task SaveAsync(CancellationToken ct) => Task.CompletedTask;
}

class FakeAudit : IAuditLogRepository
{
    public List<AuditLog> Entries = new();
    public Task AddAsync(AuditLog e, CancellationToken ct) { Entries.Add(e); return Task.CompletedTask; }
    public Task<IReadOnlyList<AuditLog>> LatestAsync(int count, CancellationToken ct) => Task.FromResult((IReadOnlyList<AuditLog>)Entries);
}

class FakeAi : IAiClient
{
    public TriageResult? Result = new(TicketCategory.Access, TicketPriority.High, "Needs payroll access", "Security");
    public Task<TriageResult?> TriageAsync(string t, string d, CancellationToken ct) => Task.FromResult(Result);
    public Task<ChatAnswer> ChatAsync(string m, CancellationToken ct) => Task.FromResult(new ChatAnswer("hi", Array.Empty<ChatSource>()));
}

public class TicketServiceTests
{
    static readonly CurrentUser Alice = new("alice@itg.local", Roles.Requester);
    static readonly CurrentUser Bob = new("bob@itg.local", Roles.Requester);
    static readonly CurrentUser Agent = new("agent@itg.local", Roles.Agent);

    static (TicketService svc, FakeTickets tickets, FakeAudit audit, FakeAi ai) Build()
    {
        var t = new FakeTickets(); var a = new FakeAudit(); var ai = new FakeAi();
        return (new TicketService(t, a, ai), t, a, ai);
    }

    [Fact]
    public async Task Create_applies_ai_triage_and_writes_audit_log()
    {
        var (svc, _, audit, _) = Build();
        var ticket = await svc.CreateAsync(Alice, new("Need payroll access", "please"), default);

        Assert.True(ticket.TriagedByAi);
        Assert.Equal(TicketCategory.Access, ticket.Category);
        Assert.Equal("Security", ticket.SuggestedTeam);
        Assert.Single(audit.Entries);
        Assert.Equal("ticket.created", audit.Entries[0].Action);
    }

    [Fact]
    public async Task Create_still_works_when_ai_is_down()
    {
        var (svc, _, _, ai) = Build();
        ai.Result = null;
        var ticket = await svc.CreateAsync(Alice, new("VPN broken", ""), default);

        Assert.False(ticket.TriagedByAi);
        Assert.Equal(TicketStatus.Open, ticket.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_rejects_blank_title(string title)
        => await Assert.ThrowsAsync<ArgumentException>(() => Build().svc.CreateAsync(Alice, new(title, ""), default));

    [Fact]
    public async Task Create_rejects_overlong_details()
        => await Assert.ThrowsAsync<ArgumentException>(() => Build().svc.CreateAsync(Alice, new("Title", new string('x', 4001)), default));

    [Fact]
    public async Task Requesters_only_see_their_own_tickets_but_agents_see_all()
    {
        var (svc, _, _, _) = Build();
        await svc.CreateAsync(Alice, new("A ticket", ""), default);
        await svc.CreateAsync(Bob, new("B ticket", ""), default);

        Assert.Equal(1, (await svc.ListAsync(Alice, null, 1, 20, default)).Total);
        Assert.Equal(2, (await svc.ListAsync(Agent, null, 1, 20, default)).Total);
    }

    [Fact]
    public async Task Requester_cannot_open_someone_elses_ticket()
    {
        var (svc, _, _, _) = Build();
        var ticket = await svc.CreateAsync(Alice, new("Private", ""), default);

        Assert.Null(await svc.GetAsync(Bob, ticket.Id, default));
        Assert.NotNull(await svc.GetAsync(Agent, ticket.Id, default));
    }

    [Fact]
    public async Task Only_staff_can_change_status_and_it_is_audited()
    {
        var (svc, _, audit, _) = Build();
        var ticket = await svc.CreateAsync(Alice, new("Fix me", ""), default);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => svc.ChangeStatusAsync(Alice, ticket.Id, TicketStatus.Closed, default));
        var updated = await svc.ChangeStatusAsync(Agent, ticket.Id, TicketStatus.Resolved, default);

        Assert.Equal(TicketStatus.Resolved, updated!.Status);
        Assert.Contains(audit.Entries, e => e.Action == "ticket.status_changed" && e.Details == "Open -> Resolved");
    }

    [Fact]
    public async Task Paging_is_clamped_to_safe_values()
    {
        var (svc, _, _, _) = Build();
        var result = await svc.ListAsync(Agent, null, -5, 100000, default);
        Assert.Equal(0, result.Total);
    }
}
