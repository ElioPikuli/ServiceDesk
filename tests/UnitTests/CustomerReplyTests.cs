using ServiceDesk.Api.Data.Entities;
using static ServiceDesk.Api.Data.Entities.TicketStatus;

namespace ServiceDesk.UnitTests;

public class CustomerReplyTests
{
    private static readonly DateTimeOffset Opened = new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = Opened.AddDays(1);

    [Theory]
    [InlineData(WaitingForCustomer)]
    [InlineData(Resolved)]
    public void Reply_that_changes_the_status_is_recorded_as_the_customers_change(TicketStatus before)
    {
        var ticket = NewTicket(before, unansweredSince: null);

        ticket.AddCustomerReply("שלום", Now);

        Assert.Equal(InProgress, ticket.Status);
        var change = Assert.Single(ticket.Events);
        Assert.Null(change.ActorId);
        Assert.Equal(before.ToString(), change.OldValue);
        Assert.Equal("InProgress", change.NewValue);
        Assert.Equal(Now, ticket.UnansweredSince);
        Assert.Equal(Now, ticket.UpdatedAt);
    }

    [Theory]
    [InlineData(New)]
    [InlineData(InProgress)]
    public void Reply_that_keeps_the_status_records_no_event(TicketStatus status)
    {
        var ticket = NewTicket(status, unansweredSince: Opened);

        ticket.AddCustomerReply("שלום", Now);

        Assert.Equal(status, ticket.Status);
        Assert.Empty(ticket.Events);
        Assert.Equal(AuthorType.Customer, Assert.Single(ticket.Messages).AuthorType);
    }

    [Fact]
    public void Writing_again_does_not_lose_the_place_in_line()
    {
        var ticket = NewTicket(New, unansweredSince: Opened);

        ticket.AddCustomerReply("יש חדש?", Now);

        Assert.Equal(Opened, ticket.UnansweredSince);
    }

    [Fact]
    public void Closed_ticket_is_left_unchanged()
    {
        var ticket = NewTicket(Closed, unansweredSince: null);

        Assert.Throws<InvalidOperationException>(() => ticket.AddCustomerReply("שלום", Now));

        Assert.Empty(ticket.Messages);
        Assert.Null(ticket.UnansweredSince);
    }

    private static Ticket NewTicket(TicketStatus status, DateTimeOffset? unansweredSince) => new()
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
        UnansweredSince = unansweredSince,
    };
}
