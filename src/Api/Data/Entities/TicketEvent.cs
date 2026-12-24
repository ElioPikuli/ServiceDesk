namespace ServiceDesk.Api.Data.Entities;

/// <summary>One change of status, priority, assignee or private link.</summary>
public class TicketEvent
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }

    /// <summary>The staff member who made the change, or null if the customer caused it.</summary>
    public Guid? ActorId { get; set; }
    public User? Actor { get; set; }

    public TicketEventType Type { get; set; }

    /// <summary>A status or priority name, or a user id. Null means nobody was assigned.</summary>
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
