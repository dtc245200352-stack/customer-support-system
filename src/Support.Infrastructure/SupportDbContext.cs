using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Support.Domain;

namespace Support.Infrastructure;

public sealed class SupportDbContext(DbContextOptions<SupportDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<TicketHistory> TicketHistory => Set<TicketHistory>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(100);
        model.Entity<AppUser>().HasIndex(u => u.NormalizedEmail).IsUnique();
        model.Entity<Team>(b => {
            b.Property(t => t.Name).HasMaxLength(100);
            b.Property(t => t.Category).HasConversion<string>().HasMaxLength(30);
            b.HasIndex(t => t.Category).IsUnique();
        });
        model.Entity<TeamMember>(b => {
            b.HasKey(t => new { t.TeamId, t.UserId });
            b.HasOne<Team>().WithMany().HasForeignKey(t => t.TeamId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<AppUser>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<Ticket>(b => {
            b.Property(t => t.Code).HasMaxLength(40);
            b.HasIndex(t => t.Code).IsUnique();
            b.Property(t => t.Title).HasMaxLength(200);
            b.Property(t => t.Description).HasMaxLength(5000);
            b.Property(t => t.Category).HasConversion<string>().HasMaxLength(30);
            b.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
            b.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(t => t.Version).IsConcurrencyToken();
            b.HasOne<AppUser>().WithMany().HasForeignKey(t => t.RequesterId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<AppUser>().WithMany().HasForeignKey(t => t.AssigneeId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Team>().WithMany().HasForeignKey(t => t.TeamId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(t => new { t.RequesterId, t.CreatedAt, t.Id });
            b.HasIndex(t => new { t.TeamId, t.Status, t.CreatedAt, t.Id });
            b.ToTable("Tickets", table => {
                table.HasCheckConstraint("CK_Ticket_Status", "\"Status\" IN ('New','Assigned','InProgress','Resolved')");
                table.HasCheckConstraint("CK_Ticket_Category", "\"Category\" IN ('Technical','Billing','General')");
                table.HasCheckConstraint("CK_Ticket_Priority", "\"Priority\" IN ('Low','Normal','High','Urgent')");
                table.HasCheckConstraint("CK_Ticket_Version", "\"Version\" > 0");
                table.HasCheckConstraint("CK_Ticket_Assignment", "\"Status\" = 'New' OR \"TeamId\" IS NOT NULL OR \"AssigneeId\" IS NOT NULL");
            });
        });
        model.Entity<TicketHistory>(b => {
            b.Property(h => h.Action).HasMaxLength(50);
            b.Property(h => h.ActorType).HasMaxLength(20);
            b.Property(h => h.OldStatus).HasConversion<string>().HasMaxLength(20);
            b.Property(h => h.NewStatus).HasConversion<string>().HasMaxLength(20);
            b.HasOne<Ticket>().WithMany().HasForeignKey(h => h.TicketId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<AppUser>().WithMany().HasForeignKey(h => h.ActorId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Team>().WithMany().HasForeignKey(h => h.OldTeamId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Team>().WithMany().HasForeignKey(h => h.NewTeamId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<AppUser>().WithMany().HasForeignKey(h => h.OldAssigneeId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<AppUser>().WithMany().HasForeignKey(h => h.NewAssigneeId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(h => new { h.TicketId, h.OccurredAt, h.Id });
        });
        model.Entity<OutboxMessage>(b => {
            b.Property(m => m.Type).HasMaxLength(100);
            b.Property(m => m.Payload).HasColumnType("jsonb");
            b.HasIndex(m => new { m.PublishedAt, m.NextAttemptAt, m.OccurredAt });
        });
        model.Entity<ProcessedMessage>(b => {
            b.HasKey(m => new { m.ConsumerName, m.EventId });
            b.Property(m => m.ConsumerName).HasMaxLength(100);
        });
    }
}
