using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Tickets;

/// <summary>For staff. Every action needs a login, see MapControllers in Program.cs.</summary>
[ApiController]
[Route("api/tickets")]
[RequestSizeLimit(64 * 1024)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
public class TicketsController(AppDbContext db, UserManager<User> users) : ControllerBase
{
    /// <summary>Lists tickets, with the customers who have waited longest for a reply first.</summary>
    [HttpGet]
    [ProducesResponseType<TicketListResponse>(StatusCodes.Status200OK, "application/json")]
    public async Task<IActionResult> List([FromQuery] TicketListQuery query, CancellationToken cancellationToken)
    {
        var tickets = query.Filter(db.Tickets);
        var total = await tickets.CountAsync(cancellationToken);
        var items = await tickets
            // PostgreSQL sorts empty values last, so answered tickets follow the unanswered ones.
            .OrderBy(t => t.UnansweredSince)
            .ThenByDescending(t => t.UpdatedAt)
            .ThenBy(t => t.Number)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new TicketListItem(
                t.Id, t.Number, t.CustomerName, t.Subject, t.Category, t.Status, t.Priority,
                t.AssignedAgent == null ? null : new StaffMember(t.AssignedAgent.Id, t.AssignedAgent.Name),
                t.CreatedAt, t.UpdatedAt, t.UnansweredSince))
            .ToListAsync(cancellationToken);

        return Ok(new TicketListResponse(total, query.Page, query.PageSize, items));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TicketDetails>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var details = await LoadDetailsAsync(id, cancellationToken);
        return details is null ? NotFound() : Ok(details);
    }

    /// <summary>Changes the status, priority or assignee.</summary>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType<TicketDetails>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Update(
        Guid id, UpdateTicketRequest request, CancellationToken cancellationToken)
    {
        var (ticket, refusal) = await FindForChangeAsync(id, request, cancellationToken);
        if (ticket is null)
            return refusal!;

        if (request.Status is { } wanted && !StatusRules.CanChange(ticket.Status, wanted))
            ModelState.AddModelError("status", $"The status cannot change from {ticket.Status} to {wanted}.");
        if (request.AssigneeId is { } assigneeId && assigneeId != ticket.AssignedAgentId
            && !await db.Users.AnyAsync(u => u.Id == assigneeId && u.Active, cancellationToken))
        {
            ModelState.AddModelError("assigneeId", "The assignee must be an active user.");
        }
        if (!ModelState.IsValid)
            return ValidationProblem();

        var now = DateTimeOffset.UtcNow;
        if (request.Priority is { } priority)
            ticket.ChangePriority(priority, CurrentUserId, now);
        if (request.ChangesAssignee)
            ticket.Assign(request.AssigneeId, CurrentUserId, now);
        if (request.Status is { } status)
            ticket.ChangeStatus(status, CurrentUserId, now);

        return await TrySaveAsync(cancellationToken)
            ? Ok(await LoadDetailsAsync(id, cancellationToken))
            : TicketHasChanged();
    }

    /// <summary>Adds a reply to the customer or an internal note.</summary>
    [HttpPost("{id:guid}/messages")]
    [ProducesResponseType<TicketDetails>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> AddMessage(
        Guid id, AddMessageRequest request, CancellationToken cancellationToken)
    {
        var (ticket, refusal) = await FindForChangeAsync(id, request, cancellationToken);
        if (ticket is null)
            return refusal!;

        var now = DateTimeOffset.UtcNow;
        if (request.IsInternal)
            ticket.AddInternalNote(request.Body.Trim(), CurrentUserId, now);
        else
            ticket.AddStaffReply(request.Body.Trim(), CurrentUserId, now);
        if (request.WaitForCustomer)
            ticket.WaitForCustomer(CurrentUserId, now);

        return await TrySaveAsync(cancellationToken)
            ? StatusCode(StatusCodes.Status201Created, await LoadDetailsAsync(id, cancellationToken))
            : TicketHasChanged();
    }

    /// <summary>Creates a new private link for the customer. The old one stops working.</summary>
    [HttpPost("{id:guid}/link")]
    [ProducesResponseType<ReplaceLinkResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> ReplaceLink(
        Guid id, ReplaceLinkRequest request, CancellationToken cancellationToken)
    {
        var (ticket, refusal) = await FindForChangeAsync(id, request, cancellationToken);
        if (ticket is null)
            return refusal!;

        var token = AccessToken.Create();
        ticket.ReplaceLink(AccessToken.Hash(token), CurrentUserId, DateTimeOffset.UtcNow);

        return await TrySaveAsync(cancellationToken)
            ? StatusCode(StatusCodes.Status201Created, new ReplaceLinkResponse(token))
            : TicketHasChanged();
    }

    /// <summary>Permanently deletes a ticket with its messages and history.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        // The database deletes the messages and history together with the ticket.
        var deleted = await db.Tickets.Where(t => t.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted == 0 ? NotFound() : NoContent();
    }

    private Guid CurrentUserId => Guid.Parse(users.GetUserId(User)!);

    /// <summary>Loads a ticket that may be changed, or the response that says why it may not.</summary>
    private async Task<(Ticket? Ticket, IActionResult? Refusal)> FindForChangeAsync(
        Guid id, TicketChangeRequest request, CancellationToken cancellationToken)
    {
        var ticket = await db.Tickets.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (ticket is null)
            return (null, NotFound());
        if (ticket.Version != request.Version)
            return (null, TicketHasChanged());
        if (StatusRules.IsReadOnly(ticket.Status))
            return (null, Problem(statusCode: StatusCodes.Status409Conflict, title: "The ticket is closed."));

        return (ticket, null);
    }

    /// <returns>False if someone else changed the ticket after it was loaded.</returns>
    private async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    private ObjectResult TicketHasChanged() => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "The ticket has changed since you opened it. Load it again before changing it.");

    private async Task<TicketDetails?> LoadDetailsAsync(Guid id, CancellationToken cancellationToken)
    {
        var ticket = await db.Tickets.AsNoTracking().AsSplitQuery()
            .Include(t => t.Messages).Include(t => t.Events)
            .SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (ticket is null)
            return null;

        // One small query for all names. Users are never deleted, so every id is found.
        var staff = await db.Users
            .Select(u => new StaffMember(u.Id, u.Name))
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        return new TicketDetails(
            ticket.Id, ticket.Number, ticket.Version,
            ticket.CustomerName, ticket.Email, ticket.Phone,
            ticket.Category, ticket.Subject, ticket.Description,
            ticket.Status, StatusRules.NextStatuses(ticket.Status), ticket.Priority,
            Staff(ticket.AssignedAgentId),
            ticket.CreatedAt, ticket.UpdatedAt, ticket.ClosedAt, ticket.UnansweredSince,
            [.. ticket.Messages.OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).Select(m =>
                new StaffMessage(m.Id, m.AuthorType, Staff(m.AuthorId), m.Body, m.IsInternal, m.CreatedAt))],
            [.. ticket.Events.OrderBy(e => e.CreatedAt).ThenBy(e => e.Id).Select(e =>
                new HistoryEntry(e.Type, Staff(e.ActorId), Value(e, e.OldValue), Value(e, e.NewValue), e.CreatedAt))]);

        StaffMember? Staff(Guid? userId) => userId is null ? null : staff[userId.Value];

        // Assignee changes store user ids, which mean nothing to a reader.
        string? Value(TicketEvent change, string? value) =>
            change.Type == TicketEventType.AssigneeChanged && value is not null
                ? staff[Guid.Parse(value)].Name
                : value;
    }
}
