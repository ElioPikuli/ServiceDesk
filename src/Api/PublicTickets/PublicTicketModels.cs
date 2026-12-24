using System.ComponentModel.DataAnnotations;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.PublicTickets;

public class OpenTicketRequest
{
    [Required, MaxLength(TicketLimits.CustomerName), PlainText]
    public string CustomerName { get; init; } = "";

    [Required, MaxLength(TicketLimits.Email), PlainText, EmailAddress]
    public string Email { get; init; } = "";

    /// <summary>Digits, spaces, dashes and brackets, with an optional leading plus.</summary>
    [Required, MaxLength(TicketLimits.Phone)]
    [RegularExpression(@"\+?[0-9(][0-9 ()\-]{6,}[0-9]", ErrorMessage = "The {0} field is not a valid phone number.")]
    public string Phone { get; init; } = "";

    [Required]
    public TicketCategory? Category { get; init; }

    [Required, MaxLength(TicketLimits.Subject), PlainText]
    public string Subject { get; init; } = "";

    [Required, MaxLength(TicketLimits.Description), PlainText(MultiLine = true)]
    public string Description { get; init; } = "";
}

/// <summary>The only response that ever contains the token.</summary>
public record OpenTicketResponse(int Number, string Token);

public class CustomerReplyRequest
{
    [Required, MaxLength(TicketLimits.MessageBody), PlainText(MultiLine = true)]
    public string Body { get; init; } = "";
}

/// <summary>What a customer may see. Has no contact details, staff names or internal notes.</summary>
public record PublicTicketResponse(
    int Number,
    TicketStatus Status,
    TicketCategory Category,
    string Subject,
    string Description,
    DateTimeOffset CreatedAt,
    IReadOnlyList<PublicMessage> Messages);

public record PublicMessage(AuthorType AuthorType, string Body, DateTimeOffset CreatedAt);
