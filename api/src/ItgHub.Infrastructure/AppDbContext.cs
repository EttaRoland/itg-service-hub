using ItgHub.Domain;
using Microsoft.EntityFrameworkCore;

namespace ItgHub.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Ticket>(t =>
        {
            t.Property(x => x.Title).HasMaxLength(200).IsRequired();
            t.Property(x => x.RequesterEmail).HasMaxLength(320).IsRequired();
            t.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            t.Property(x => x.Category).HasConversion<string>().HasMaxLength(20);
            t.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
            // Indexes match the queries we actually run (list by requester, filter by status, newest first).
            t.HasIndex(x => new { x.RequesterEmail, x.CreatedAtUtc });
            t.HasIndex(x => new { x.Status, x.CreatedAtUtc });
        });
        b.Entity<AuditLog>(a =>
        {
            a.HasIndex(x => x.AtUtc);
            a.HasIndex(x => x.TicketId);
        });
    }
}
