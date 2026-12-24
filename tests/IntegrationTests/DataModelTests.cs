using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.IntegrationTests;

public class DataModelTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task Migrations_match_the_entities()
    {
        await using var db = database.CreateContext();

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Tickets_get_increasing_numbers_from_1001()
    {
        var first = await SaveAsync(NewTicket());
        var second = await SaveAsync(NewTicket());

        Assert.True(first.Number >= 1001);
        Assert.True(second.Number > first.Number);
    }

    [Fact]
    public async Task Ticket_without_a_phone_is_rejected()
    {
        var ticket = NewTicket();
        ticket.Phone = null!;

        await AssertRejectedAsync(ticket, PostgresErrorCodes.NotNullViolation, "Phone");
    }

    [Fact]
    public async Task Two_tickets_cannot_share_a_link_token()
    {
        var first = await SaveAsync(NewTicket());
        var second = NewTicket();
        second.TokenHash = first.TokenHash;

        await AssertRejectedAsync(second, PostgresErrorCodes.UniqueViolation, "IX_Tickets_TokenHash");
    }

    [Theory]
    [InlineData(TicketStatus.Closed, false)]
    [InlineData(TicketStatus.Resolved, true)]
    public async Task Closing_time_must_match_the_status(TicketStatus status, bool hasClosingTime)
    {
        var ticket = NewTicket();
        ticket.Status = status;
        ticket.ClosedAt = hasClosingTime ? DateTimeOffset.UtcNow : null;

        await AssertRejectedAsync(
            ticket, PostgresErrorCodes.CheckViolation, "CK_Tickets_ClosedAt_only_when_closed");
    }

    [Fact]
    public async Task Customer_message_cannot_be_an_internal_note()
    {
        var ticket = NewTicket();
        ticket.Messages.Add(NewMessage(AuthorType.Customer, isInternal: true));

        await AssertRejectedAsync(ticket, PostgresErrorCodes.CheckViolation, "CK_Messages_Author");
    }

    [Fact]
    public async Task Agent_message_needs_an_author()
    {
        var ticket = NewTicket();
        ticket.Messages.Add(NewMessage(AuthorType.Agent));

        await AssertRejectedAsync(ticket, PostgresErrorCodes.CheckViolation, "CK_Messages_Author");
    }

    [Fact]
    public async Task Two_users_cannot_share_an_email()
    {
        var first = await SaveAsync(NewUser());
        var second = NewUser();
        second.NormalizedEmail = first.NormalizedEmail;

        await AssertRejectedAsync(second, PostgresErrorCodes.UniqueViolation, "EmailIndex");
    }

    [Fact]
    public async Task Second_edit_of_the_same_ticket_version_fails()
    {
        var saved = await SaveAsync(NewTicket());
        await using var firstEditor = database.CreateContext();
        await using var secondEditor = database.CreateContext();
        var firstCopy = await firstEditor.Tickets.SingleAsync(t => t.Id == saved.Id);
        var secondCopy = await secondEditor.Tickets.SingleAsync(t => t.Id == saved.Id);

        firstCopy.Priority = TicketPriority.High;
        await firstEditor.SaveChangesAsync();
        secondCopy.Priority = TicketPriority.Low;

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondEditor.SaveChangesAsync());
    }

    [Fact]
    public async Task Deleting_a_ticket_deletes_its_messages_and_events_but_not_the_agent()
    {
        var agent = await SaveAsync(NewUser());
        var ticket = NewTicket();
        ticket.AssignedAgentId = agent.Id;
        var message = NewMessage(AuthorType.Agent);
        message.AuthorId = agent.Id;
        ticket.Messages.Add(message);
        ticket.Events.Add(new TicketEvent { Type = TicketEventType.AssigneeChanged, ActorId = agent.Id });
        await SaveAsync(ticket);

        // Deleted in the database directly, so the database itself must do the clean-up.
        await using var db = database.CreateContext();
        await db.Tickets.Where(t => t.Id == ticket.Id).ExecuteDeleteAsync();

        Assert.False(await db.Messages.AnyAsync(m => m.TicketId == ticket.Id));
        Assert.False(await db.TicketEvents.AnyAsync(e => e.TicketId == ticket.Id));
        Assert.True(await db.Users.AnyAsync(u => u.Id == agent.Id));
    }

    [Fact]
    public async Task User_with_an_assigned_ticket_cannot_be_deleted()
    {
        var agent = await SaveAsync(NewUser());
        var ticket = NewTicket();
        ticket.AssignedAgentId = agent.Id;
        await SaveAsync(ticket);
        await using var db = database.CreateContext();

        var error = await Assert.ThrowsAsync<PostgresException>(
            () => db.Users.Where(u => u.Id == agent.Id).ExecuteDeleteAsync());

        // ON DELETE RESTRICT has its own code, separate from an ordinary foreign key error.
        Assert.Contains(error.SqlState,
            new[] { PostgresErrorCodes.RestrictViolation, PostgresErrorCodes.ForeignKeyViolation });
    }

    private async Task<T> SaveAsync<T>(T entity) where T : class
    {
        await using var db = database.CreateContext();
        db.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    private async Task AssertRejectedAsync<T>(T entity, string sqlState, string columnOrConstraint)
        where T : class
    {
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(entity));
        var postgres = Assert.IsType<PostgresException>(error.InnerException);
        Assert.Equal(sqlState, postgres.SqlState);
        Assert.Equal(columnOrConstraint, postgres.ConstraintName ?? postgres.ColumnName);
    }

    private static Ticket NewTicket() => new()
    {
        TokenHash = RandomNumberGenerator.GetBytes(32),
        CustomerName = "לקוח בדיקה",
        Email = "customer@example.com",
        Phone = "050-0000000",
        Subject = "נושא",
        Description = "תיאור",
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow,
    };

    private static Message NewMessage(AuthorType authorType, bool isInternal = false) => new()
    {
        AuthorType = authorType,
        IsInternal = isInternal,
        Body = "הודעה",
        CreatedAt = DateTimeOffset.UtcNow,
    };

    private static User NewUser()
    {
        var email = $"{Guid.NewGuid()}@example.com";
        return new User
        {
            Name = "נציג בדיקה",
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
        };
    }
}
