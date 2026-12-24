namespace ServiceDesk.Api.Data.Entities;

public class Ticket
{
    public Guid Id { get; set; }

    /// <summary>The number people use for the ticket. PostgreSQL assigns it.</summary>
    public int Number { get; private set; }

    /// <summary>Hash of the customer's private link token. The token itself is never stored.</summary>
    public required byte[] TokenHash { get; set; }

    public required string CustomerName { get; set; }
    public required string Email { get; set; }
    public required string Phone { get; set; }

    public TicketCategory Category { get; set; }
    public required string Subject { get; set; }
    public required string Description { get; set; }

    public TicketStatus Status { get; set; } = TicketStatus.New;
    public TicketPriority Priority { get; set; } = TicketPriority.Normal;

    public Guid? AssignedAgentId { get; set; }
    public User? AssignedAgent { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }

    /// <summary>When the customer began waiting for a reply, or null if staff replied last.</summary>
    public DateTimeOffset? UnansweredSince { get; set; }

    /// <summary>Changes on every save, so two people cannot overwrite each other's edits.</summary>
    public uint Version { get; private set; }

    public List<Message> Messages { get; } = [];
    public List<TicketEvent> Events { get; } = [];
}
