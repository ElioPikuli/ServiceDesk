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

    /// <summary>When the customer began waiting for a reply, or null if nobody owes them one.</summary>
    public DateTimeOffset? UnansweredSince { get; set; }

    /// <summary>Changes on every save, so two people cannot overwrite each other's edits.</summary>
    public uint Version { get; private set; }

    public List<Message> Messages { get; } = [];
    public List<TicketEvent> Events { get; } = [];

    // Every change goes through the methods below, so the history, the times and the place in
    // line stay correct. They throw InvalidOperationException if the rules forbid the change.

    /// <summary>Adds a customer's reply and makes the status change that follows from it.</summary>
    public void AddCustomerReply(string body, DateTimeOffset now)
    {
        var newStatus = StatusRules.AfterCustomerReply(Status);

        Messages.Add(new Message { AuthorType = AuthorType.Customer, Body = body, CreatedAt = now });
        if (newStatus != Status)
            SetStatus(newStatus, actorId: null, now);

        // Keeps the time of the first unanswered message, so writing again doesn't lose the place in line.
        UnansweredSince ??= now;
        UpdatedAt = now;
    }

    /// <summary>Adds a reply that the customer can read.</summary>
    public void AddStaffReply(string body, Guid authorId, DateTimeOffset now)
    {
        AddStaffMessage(body, authorId, isInternal: false, now);
        UnansweredSince = null;
    }

    /// <summary>Adds a note that only staff can read. The customer is still waiting for a reply.</summary>
    public void AddInternalNote(string body, Guid authorId, DateTimeOffset now) =>
        AddStaffMessage(body, authorId, isInternal: true, now);

    public void ChangeStatus(TicketStatus status, Guid actorId, DateTimeOffset now)
    {
        if (!StatusRules.CanChange(Status, status))
            throw new InvalidOperationException($"A ticket cannot go from {Status} to {status}.");

        SetStatus(status, actorId, now);
        // In these statuses nobody owes the customer a reply, even if staff answered by phone.
        if (status is TicketStatus.WaitingForCustomer or TicketStatus.Resolved or TicketStatus.Closed)
            UnansweredSince = null;
        UpdatedAt = now;
    }

    /// <summary>Moves the ticket to Waiting for customer, through In progress when the rules need it.</summary>
    public void WaitForCustomer(Guid actorId, DateTimeOffset now)
    {
        if (Status == TicketStatus.WaitingForCustomer)
            return;

        if (!StatusRules.CanChange(Status, TicketStatus.WaitingForCustomer))
        {
            ChangeStatus(TicketStatus.InProgress, actorId, now);
            // Keeps the two changes in order in the history.
            now = now.AddMicroseconds(1);
        }
        ChangeStatus(TicketStatus.WaitingForCustomer, actorId, now);
    }

    public void ChangePriority(TicketPriority priority, Guid actorId, DateTimeOffset now)
    {
        ThrowIfReadOnly();
        if (priority == Priority)
            return;

        AddEvent(TicketEventType.PriorityChanged, Priority.ToString(), priority.ToString(), actorId, now);
        Priority = priority;
        UpdatedAt = now;
    }

    /// <param name="agentId">The new assignee, or null to assign nobody.</param>
    public void Assign(Guid? agentId, Guid actorId, DateTimeOffset now)
    {
        ThrowIfReadOnly();
        if (agentId == AssignedAgentId)
            return;

        AddEvent(TicketEventType.AssigneeChanged, AssignedAgentId?.ToString(), agentId?.ToString(), actorId, now);
        AssignedAgentId = agentId;
        UpdatedAt = now;
    }

    /// <summary>Replaces the customer's private link. The old link stops working.</summary>
    public void ReplaceLink(byte[] tokenHash, Guid actorId, DateTimeOffset now)
    {
        ThrowIfReadOnly();
        AddEvent(TicketEventType.LinkReplaced, null, null, actorId, now);
        TokenHash = tokenHash;
        UpdatedAt = now;
    }

    private void AddStaffMessage(string body, Guid authorId, bool isInternal, DateTimeOffset now)
    {
        ThrowIfReadOnly();
        Messages.Add(new Message
        {
            AuthorType = AuthorType.Agent,
            AuthorId = authorId,
            Body = body,
            IsInternal = isInternal,
            CreatedAt = now,
        });
        UpdatedAt = now;
    }

    private void SetStatus(TicketStatus status, Guid? actorId, DateTimeOffset now)
    {
        AddEvent(TicketEventType.StatusChanged, Status.ToString(), status.ToString(), actorId, now);
        Status = status;
        ClosedAt = status == TicketStatus.Closed ? now : null;
    }

    private void AddEvent(
        TicketEventType type, string? oldValue, string? newValue, Guid? actorId, DateTimeOffset now) =>
        Events.Add(new TicketEvent
        {
            Type = type,
            ActorId = actorId,
            OldValue = oldValue,
            NewValue = newValue,
            CreatedAt = now,
        });

    private void ThrowIfReadOnly()
    {
        if (StatusRules.IsReadOnly(Status))
            throw new InvalidOperationException("A closed ticket cannot be changed.");
    }
}
