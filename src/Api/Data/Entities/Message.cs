namespace ServiceDesk.Api.Data.Entities;

public class Message
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }

    public AuthorType AuthorType { get; set; }

    /// <summary>The staff member who wrote the message, or null for the customer.</summary>
    public Guid? AuthorId { get; set; }
    public User? Author { get; set; }

    public required string Body { get; set; }

    /// <summary>Internal notes are for staff only and must never reach the customer.</summary>
    public bool IsInternal { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
