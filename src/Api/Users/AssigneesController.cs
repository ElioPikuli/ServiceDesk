using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Data;
using ServiceDesk.Api.Tickets;

namespace ServiceDesk.Api.Users;

/// <summary>The part of the user list that every agent needs, kept apart from the admin endpoints.</summary>
[ApiController]
[Route("api/users/assignees")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
public class AssigneesController(AppDbContext db) : ControllerBase
{
    /// <summary>Lists the names of the active staff, who can be assigned to tickets.</summary>
    [HttpGet]
    [ProducesResponseType<List<StaffMember>>(StatusCodes.Status200OK, "application/json")]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await db.Users
            .Where(u => u.Active)
            .OrderBy(u => u.Name).ThenBy(u => u.Id)
            .Select(u => new StaffMember(u.Id, u.Name))
            .ToListAsync(cancellationToken));
}
