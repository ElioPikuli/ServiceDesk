using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Tickets;

/// <summary>
/// The filters of the ticket list. A filter can be repeated to accept several values, such as
/// ?status=New&amp;status=InProgress. Different filters must all match.
/// </summary>
public class TicketListQuery
{
    [FromQuery(Name = "status")]
    public List<TicketStatus> Status { get; init; } = [];

    [FromQuery(Name = "priority")]
    public List<TicketPriority> Priority { get; init; } = [];

    [FromQuery(Name = "category")]
    public List<TicketCategory> Category { get; init; } = [];

    [FromQuery(Name = "assigneeId")]
    public Guid? AssigneeId { get; init; }

    /// <summary>Only tickets that are assigned to nobody.</summary>
    [FromQuery(Name = "unassigned")]
    public bool Unassigned { get; init; }

    /// <summary>A ticket number, or part of the customer's name or the subject.</summary>
    [FromQuery(Name = "search"), MaxLength(TicketLimits.Subject), PlainText]
    public string? Search { get; init; }

    [FromQuery(Name = "page"), Range(1, 1_000_000)]
    public int Page { get; init; } = 1;

    [FromQuery(Name = "pageSize"), Range(1, 100)]
    public int PageSize { get; init; } = 25;

    public IQueryable<Ticket> Filter(IQueryable<Ticket> tickets)
    {
        if (Status.Count > 0)
            tickets = tickets.Where(t => Status.Contains(t.Status));
        if (Priority.Count > 0)
            tickets = tickets.Where(t => Priority.Contains(t.Priority));
        if (Category.Count > 0)
            tickets = tickets.Where(t => Category.Contains(t.Category));
        if (AssigneeId is not null)
            tickets = tickets.Where(t => t.AssignedAgentId == AssigneeId);
        if (Unassigned)
            tickets = tickets.Where(t => t.AssignedAgentId == null);

        var search = Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var pattern = $"%{EscapeLike(search)}%";
            int? number = int.TryParse(search.TrimStart('#'), out var parsed) ? parsed : null;
            tickets = tickets.Where(t =>
                t.Number == number
                || EF.Functions.ILike(t.CustomerName, pattern, "\\")
                || EF.Functions.ILike(t.Subject, pattern, "\\"));
        }

        return tickets;
    }

    // Without this, a search for "50%" would treat the percent sign as "anything".
    private static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
