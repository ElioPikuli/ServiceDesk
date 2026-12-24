using ServiceDesk.Api.Data.Entities;
using ServiceDesk.Api.Tickets;
using static ServiceDesk.Api.Data.Entities.TicketStatus;

namespace ServiceDesk.UnitTests;

public class StatusRulesTests
{
    // Written out separately from the code under test. Every pair not listed is forbidden.
    private static readonly HashSet<(TicketStatus From, TicketStatus To)> Allowed =
    [
        (New, InProgress),
        (InProgress, WaitingForCustomer),
        (InProgress, Resolved),
        (WaitingForCustomer, InProgress),
        (WaitingForCustomer, Resolved),
        (Resolved, InProgress),
        (Resolved, Closed),
    ];

    public static TheoryData<TicketStatus, TicketStatus> AllowedChanges => Pairs(allowed: true);
    public static TheoryData<TicketStatus, TicketStatus> ForbiddenChanges => Pairs(allowed: false);

    [Theory]
    [MemberData(nameof(AllowedChanges))]
    public void Change_is_allowed(TicketStatus from, TicketStatus to) =>
        Assert.True(StatusRules.CanChange(from, to));

    [Theory]
    [MemberData(nameof(ForbiddenChanges))]
    public void Change_is_forbidden(TicketStatus from, TicketStatus to) =>
        Assert.False(StatusRules.CanChange(from, to));

    [Theory]
    [InlineData(New, New)]
    [InlineData(InProgress, InProgress)]
    [InlineData(WaitingForCustomer, InProgress)]
    [InlineData(Resolved, InProgress)]
    public void Customer_reply_sets_the_status(TicketStatus before, TicketStatus after) =>
        Assert.Equal(after, StatusRules.AfterCustomerReply(before));

    [Fact]
    public void Customer_cannot_reply_to_a_closed_ticket() =>
        Assert.Throws<InvalidOperationException>(() => StatusRules.AfterCustomerReply(Closed));

    [Theory]
    [InlineData(New, false)]
    [InlineData(InProgress, false)]
    [InlineData(WaitingForCustomer, false)]
    [InlineData(Resolved, false)]
    [InlineData(Closed, true)]
    public void Only_closed_tickets_are_read_only(TicketStatus status, bool readOnly) =>
        Assert.Equal(readOnly, StatusRules.IsReadOnly(status));

    private static TheoryData<TicketStatus, TicketStatus> Pairs(bool allowed)
    {
        var pairs = new TheoryData<TicketStatus, TicketStatus>();
        foreach (var from in Enum.GetValues<TicketStatus>())
            foreach (var to in Enum.GetValues<TicketStatus>())
                if (Allowed.Contains((from, to)) == allowed)
                    pairs.Add(from, to);
        return pairs;
    }
}
