using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data;
using ServiceDesk.Api.Data.Entities;
using ServiceDesk.Api.Tickets;

namespace ServiceDesk.Api.PublicTickets;

/// <summary>For customers, who have no account. The token in their private link gives access.</summary>
[ApiController]
[AllowAnonymous]
[Route("api/public/tickets")]
[RequestSizeLimit(64 * 1024)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PublicTicketsController(AppDbContext db) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting(RateLimits.OpenTicket)]
    [ProducesResponseType<OpenTicketResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Open(OpenTicketRequest request, CancellationToken cancellationToken)
    {
        var token = AccessToken.Create();
        var now = DateTimeOffset.UtcNow;
        var ticket = new Ticket
        {
            TokenHash = AccessToken.Hash(token),
            CustomerName = request.CustomerName.Trim(),
            Email = request.Email.Trim(),
            Phone = request.Phone.Trim(),
            Category = request.Category!.Value,
            Subject = request.Subject.Trim(),
            Description = request.Description.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
            UnansweredSince = now,
        };
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new OpenTicketResponse(ticket.Number, token));
    }

    [HttpGet("{token}")]
    [EnableRateLimiting(RateLimits.ViewTicket)]
    [ProducesResponseType<PublicTicketResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Get(string token, CancellationToken cancellationToken)
    {
        var ticket = await FindAsync(token, cancellationToken);
        return ticket is null ? NotFound() : Ok(ticket);
    }

    /// <summary>Adds a customer reply and returns the updated ticket.</summary>
    [HttpPost("{token}/messages")]
    [EnableRateLimiting(RateLimits.Reply)]
    [ProducesResponseType<PublicTicketResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Reply(
        string token, CustomerReplyRequest request, CancellationToken cancellationToken)
    {
        var tokenHash = AccessToken.Hash(token);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Locks the ticket until the reply is saved. A customer should not lose a message
        // because an agent changed the ticket at the same moment.
        var ticket = await db.Tickets
            .FromSql($"""SELECT *, xmin FROM "Tickets" WHERE "TokenHash" = {tokenHash} FOR UPDATE""")
            .SingleOrDefaultAsync(cancellationToken);

        if (ticket is null)
            return NotFound();
        if (StatusRules.IsReadOnly(ticket.Status))
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "The ticket is closed.");

        ticket.AddCustomerReply(request.Body.Trim(), DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, await FindAsync(token, cancellationToken));
    }

    // Selects only what a customer may see, so internal notes never leave the database.
    private Task<PublicTicketResponse?> FindAsync(string token, CancellationToken cancellationToken)
    {
        var tokenHash = AccessToken.Hash(token);
        return db.Tickets
            .Where(t => t.TokenHash == tokenHash)
            .Select(t => new PublicTicketResponse(
                t.Number, t.Status, t.Category, t.Subject, t.Description, t.CreatedAt,
                t.Messages
                    .Where(m => !m.IsInternal)
                    .OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
                    .Select(m => new PublicMessage(m.AuthorType, m.Body, m.CreatedAt))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
