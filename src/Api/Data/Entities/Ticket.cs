using ServiceDesk.Api.Tickets;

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

    /// <summary>Adds a customer's reply and makes the status change that follows from it.</summary>
    /// <exception cref="InvalidOperationException">The ticket is closed.</exception>
    public void AddCustomerReply(string body, DateTimeOffset now)
    {
        var newStatus = StatusRules.AfterCustomerReply(Status);

        Messages.Add(new Message { AuthorType = AuthorType.Customer, Body = body, CreatedAt = now });
        if (newStatus != Status)
        {
            Events.Add(new TicketEvent
            {
                Type = TicketEventType.StatusChanged,
                OldValue = Status.ToString(),
                NewValue = newStatus.ToString(),
                CreatedAt = now,
            });
            Status = newStatus;
        }

        // Keeps the time of the first unanswered message, so writing again doesn't lose the place in line.
        UnansweredSince ??= now;
        UpdatedAt = now;
    }
}
