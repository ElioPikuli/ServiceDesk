using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Tickets;

/// <summary>The only place that decides how a ticket's status may change.</summary>
public static class StatusRules
{
    /// <summary>Whether staff may move a ticket from one status to another.</summary>
    public static bool CanChange(TicketStatus from, TicketStatus to) => (from, to) switch
    {
        (TicketStatus.New, TicketStatus.InProgress) => true,
        (TicketStatus.InProgress, TicketStatus.WaitingForCustomer or TicketStatus.Resolved) => true,
        (TicketStatus.WaitingForCustomer, TicketStatus.InProgress or TicketStatus.Resolved) => true,
        (TicketStatus.Resolved, TicketStatus.InProgress or TicketStatus.Closed) => true,
        _ => false,
    };

    /// <summary>The statuses staff can choose next, so the front end needs no copy of the rules.</summary>
    public static IReadOnlyList<TicketStatus> NextStatuses(TicketStatus from) =>
        [.. Enum.GetValues<TicketStatus>().Where(to => CanChange(from, to))];

    /// <summary>Closed tickets accept no messages, notes or changes.</summary>
    public static bool IsReadOnly(TicketStatus status) => status == TicketStatus.Closed;

    /// <summary>The status a ticket has after its customer replies.</summary>
    public static TicketStatus AfterCustomerReply(TicketStatus current)
    {
        if (IsReadOnly(current))
            throw new InvalidOperationException("A closed ticket does not accept replies.");

        return current is TicketStatus.WaitingForCustomer or TicketStatus.Resolved
            ? TicketStatus.InProgress
            : current;
    }
}
