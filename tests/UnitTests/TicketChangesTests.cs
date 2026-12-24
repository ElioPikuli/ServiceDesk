using ServiceDesk.Api.Data.Entities;
using ServiceDesk.Api.Tickets;
using static ServiceDesk.Api.Data.Entities.TicketStatus;

namespace ServiceDesk.UnitTests;

public class TicketChangesTests
{
    private static readonly Guid Agent = Guid.NewGuid();
    private static readonly DateTimeOffset Opened = new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = Opened.AddDays(1);

    [Fact]
    public void Staff_reply_answers_the_customer_but_an_internal_note_does_not()
    {
        var ticket = NewTicket(InProgress);

        ticket.AddInternalNote("לבדוק במלאי", Agent, Now);
        Assert.Equal(Opened, ticket.UnansweredSince);
        Assert.True(Assert.Single(ticket.Messages).IsInternal);

        ticket.AddStaffReply("יש במלאי", Agent, Now);
        Assert.Null(ticket.UnansweredSince);
        Assert.Equal(InProgress, ticket.Status);
        Assert.Empty(ticket.Events);
    }

    [Theory]
    [InlineData(New, new[] { InProgress, WaitingForCustomer })]
    [InlineData(InProgress, new[] { WaitingForCustomer })]
    [InlineData(WaitingForCustomer, new TicketStatus[0])]
    [InlineData(Resolved, new[] { InProgress, WaitingForCustomer })]
    public void Waiting_for_the_customer_follows_the_rules_step_by_step(TicketStatus from, TicketStatus[] steps)
    {
        var ticket = NewTicket(from);

        ticket.WaitForCustomer(Agent, Now);

        Assert.Equal(WaitingForCustomer, ticket.Status);
        Assert.Equal(steps.Select(s => s.ToString()), ticket.Events.OrderBy(e => e.CreatedAt).Select(e => e.NewValue));
        Assert.Equal(ticket.Events.Count, ticket.Events.Select(e => e.CreatedAt).Distinct().Count());
    }

    [Theory]
    [InlineData(New, InProgress, true)]
    [InlineData(InProgress, WaitingForCustomer, false)]
    [InlineData(InProgress, Resolved, false)]
    [InlineData(Resolved, Closed, false)]
    public void Customer_keeps_waiting_only_while_staff_owe_a_reply(TicketStatus from, TicketStatus to, bool waiting)
    {
        var ticket = NewTicket(from);

        ticket.ChangeStatus(to, Agent, Now);

        Assert.Equal(waiting, ticket.UnansweredSince is not null);
        Assert.Equal(to == Closed ? Now : null, ticket.ClosedAt);
        Assert.Equal(Now, ticket.UpdatedAt);
    }

    [Fact]
    public void Forbidden_status_change_leaves_the_ticket_unchanged()
    {
        var ticket = NewTicket(New);

        Assert.Throws<InvalidOperationException>(() => ticket.ChangeStatus(Closed, Agent, Now));

        Assert.Equal(New, ticket.Status);
        Assert.Empty(ticket.Events);
    }

    [Fact]
    public void Setting_the_same_priority_or_assignee_records_nothing()
    {
        var ticket = NewTicket(New);

        ticket.ChangePriority(TicketPriority.Normal, Agent, Now);
        ticket.Assign(null, Agent, Now);

        Assert.Empty(ticket.Events);
        Assert.Equal(Opened, ticket.UpdatedAt);
    }

    [Fact]
    public void Closed_ticket_refuses_every_change()
    {
        var ticket = NewTicket(Closed);
        Action[] changes =
        [
            () => ticket.AddStaffReply("שלום", Agent, Now),
            () => ticket.AddInternalNote("הערה", Agent, Now),
            () => ticket.ChangeStatus(InProgress, Agent, Now),
            () => ticket.WaitForCustomer(Agent, Now),
            () => ticket.ChangePriority(TicketPriority.High, Agent, Now),
            () => ticket.Assign(Agent, Agent, Now),
            () => ticket.ReplaceLink([1], Agent, Now),
        ];

        Assert.All(changes, change => Assert.Throws<InvalidOperationException>(change));
        Assert.Empty(ticket.Messages);
        Assert.Empty(ticket.Events);
        Assert.Equal(Opened, ticket.UpdatedAt);
    }

    [Fact]
    public void Next_statuses_are_the_allowed_changes()
    {
        Assert.Equal([InProgress], StatusRules.NextStatuses(New));
        Assert.Equal([InProgress, Closed], StatusRules.NextStatuses(Resolved));
        Assert.Empty(StatusRules.NextStatuses(Closed));
    }

    private static Ticket NewTicket(TicketStatus status) => new()
    {
        TokenHash = [],
        CustomerName = "לקוח בדיקה",
        Email = "customer@example.com",
        Phone = "050-0000000",
        Subject = "נושא",
        Description = "תיאור",
        Status = status,
        CreatedAt = Opened,
        UpdatedAt = Opened,
        UnansweredSince = Opened,
    };
}
