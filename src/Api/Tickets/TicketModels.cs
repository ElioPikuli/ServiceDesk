using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Tickets;

public record StaffMember(Guid Id, string Name);

public record TicketListResponse(int Total, int Page, int PageSize, IReadOnlyList<TicketListItem> Items);

public record TicketListItem(
    Guid Id,
    int Number,
    string CustomerName,
    string Subject,
    TicketCategory Category,
    TicketStatus Status,
    TicketPriority Priority,
    StaffMember? Assignee,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? UnansweredSince);

/// <summary>Everything staff may see about a ticket.</summary>
/// <param name="Version">Must be sent back with every change.</param>
/// <param name="NextStatuses">The statuses this ticket can move to now.</param>
public record TicketDetails(
    Guid Id,
    int Number,
    uint Version,
    string CustomerName,
    string Email,
    string Phone,
    TicketCategory Category,
    string Subject,
    string Description,
    TicketStatus Status,
    IReadOnlyList<TicketStatus> NextStatuses,
    TicketPriority Priority,
    StaffMember? Assignee,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ClosedAt,
    DateTimeOffset? UnansweredSince,
    IReadOnlyList<StaffMessage> Messages,
    IReadOnlyList<HistoryEntry> History);

/// <param name="Author">Null when the customer wrote the message.</param>
public record StaffMessage(
    Guid Id, AuthorType AuthorType, StaffMember? Author, string Body, bool IsInternal, DateTimeOffset CreatedAt);

/// <param name="Actor">Null when the customer caused the change.</param>
/// <param name="OldValue">A status or priority, or the name of the previous assignee.</param>
public record HistoryEntry(
    TicketEventType Type, StaffMember? Actor, string? OldValue, string? NewValue, DateTimeOffset CreatedAt);

/// <summary>
/// Every change says which version of the ticket the user was looking at. If the ticket has
/// changed since, the request is refused, so nobody acts on a conversation they haven't seen.
/// </summary>
public abstract class TicketChangeRequest
{
    [Required]
    public uint? Version { get; init; }
}

/// <summary>Fields that are left out stay as they are.</summary>
public class UpdateTicketRequest : TicketChangeRequest
{
    public TicketStatus? Status { get; init; }
    public TicketPriority? Priority { get; init; }

    /// <summary>The new assignee, or null to assign nobody.</summary>
    public Guid? AssigneeId
    {
        get;
        init
        {
            field = value;
            ChangesAssignee = true;
        }
    }

    /// <summary>Tells "assigneeId": null apart from leaving the field out.</summary>
    [JsonIgnore]
    public bool ChangesAssignee { get; private init; }
}

public class AddMessageRequest : TicketChangeRequest, IValidatableObject
{
    [Required, MaxLength(TicketLimits.MessageBody), PlainText(MultiLine = true)]
    public string Body { get; init; } = "";

    /// <summary>True for a note that the customer never sees.</summary>
    public bool IsInternal { get; init; }

    /// <summary>Also moves the ticket to Waiting for customer.</summary>
    public bool WaitForCustomer { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IsInternal && WaitForCustomer)
            yield return new ValidationResult("An internal note cannot wait for the customer.", ["waitForCustomer"]);
    }
}

public class ReplaceLinkRequest : TicketChangeRequest;

/// <summary>The only response that contains the new token.</summary>
public record ReplaceLinkResponse(string Token);
