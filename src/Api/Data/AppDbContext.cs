using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Data;

// IdentityUserContext rather than IdentityDbContext: roles are a column on User,
// so the separate role tables are not needed.
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<User, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<TicketEvent> TicketEvents => Set<TicketEvent>();

    /// <summary>The keys that protect login cookies, kept so a restart doesn't log staff out.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        base.ConfigureConventions(builder);

        // Stored as names, so the data is readable and reordering an enum is safe.
        builder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<User>(user =>
        {
            user.Property(u => u.Name).HasMaxLength(User.MaxNameLength);
            user.HasIndex(u => u.NormalizedEmail).IsUnique();
        });

        builder.HasSequence<int>("TicketNumbers").StartsAt(1001);

        builder.Entity<Ticket>(ticket =>
        {
            ticket.Property(t => t.Number).HasDefaultValueSql("nextval('\"TicketNumbers\"')");
            ticket.HasIndex(t => t.Number).IsUnique();
            ticket.HasIndex(t => t.TokenHash).IsUnique();
            ticket.HasIndex(t => t.UnansweredSince);

            ticket.Property(t => t.CustomerName).HasMaxLength(TicketLimits.CustomerName);
            ticket.Property(t => t.Email).HasMaxLength(TicketLimits.Email);
            ticket.Property(t => t.Phone).HasMaxLength(TicketLimits.Phone);
            ticket.Property(t => t.Subject).HasMaxLength(TicketLimits.Subject);
            ticket.Property(t => t.Description).HasMaxLength(TicketLimits.Description);
            ticket.Property(t => t.Version).IsRowVersion();

            ticket.HasOne(t => t.AssignedAgent).WithMany()
                .HasForeignKey(t => t.AssignedAgentId).OnDelete(DeleteBehavior.Restrict);
            ticket.HasMany(t => t.Messages).WithOne()
                .HasForeignKey(m => m.TicketId).OnDelete(DeleteBehavior.Cascade);
            ticket.HasMany(t => t.Events).WithOne()
                .HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.Cascade);

            ticket.ToTable(table => table.HasCheckConstraint(
                "CK_Tickets_ClosedAt_only_when_closed",
                """("Status" = 'Closed') = ("ClosedAt" IS NOT NULL)"""));
        });

        builder.Entity<Message>(message =>
        {
            message.HasIndex(m => new { m.TicketId, m.CreatedAt });
            message.Property(m => m.Body).HasMaxLength(TicketLimits.MessageBody);
            message.HasOne(m => m.Author).WithMany()
                .HasForeignKey(m => m.AuthorId).OnDelete(DeleteBehavior.Restrict);

            message.ToTable(table => table.HasCheckConstraint(
                "CK_Messages_Author",
                """
                ("AuthorType" = 'Customer' AND "AuthorId" IS NULL AND NOT "IsInternal")
                OR ("AuthorType" = 'Agent' AND "AuthorId" IS NOT NULL)
                """));
        });

        builder.Entity<TicketEvent>(ticketEvent =>
        {
            ticketEvent.HasIndex(e => new { e.TicketId, e.CreatedAt });
            ticketEvent.Property(e => e.OldValue).HasMaxLength(100);
            ticketEvent.Property(e => e.NewValue).HasMaxLength(100);
            ticketEvent.HasOne(e => e.Actor).WithMany()
                .HasForeignKey(e => e.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
