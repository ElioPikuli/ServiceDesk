using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Data;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Users;

/// <summary>User management, for admins only. Users are disabled, never deleted.</summary>
[ApiController]
[Route("api/users")]
[Authorize(Roles = nameof(UserRole.Admin))]
[RequestSizeLimit(4 * 1024)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
public class UsersController(AppDbContext db, UserManager<User> users) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<UserDetails>>(StatusCodes.Status200OK, "application/json")]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await db.Users.AsNoTracking()
            .OrderBy(u => u.Name).ThenBy(u => u.Id)
            .Select(u => ToDetails(u))
            .ToListAsync(cancellationToken));

    /// <summary>Creates a user with a temporary password, for the admin to pass on.</summary>
    [HttpPost]
    [ProducesResponseType<CreateUserResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Create(CreateUserRequest request)
    {
        var (user, password, error) = await StaffAccounts.CreateAsync(
            users, request.Name, request.Email, request.Role!.Value);
        if (user is null)
        {
            ModelState.AddModelError("email", error!);
            return ValidationProblem();
        }

        return StatusCode(StatusCodes.Status201Created, new CreateUserResponse(ToDetails(user), password!));
    }

    /// <summary>Changes a user's name or role, or disables or enables them.</summary>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType<UserDetails>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Update(
        Guid id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Locks the active admins until this change is saved. Otherwise two admins could
        // disable each other at the same moment and leave nobody in charge.
        var activeAdmins = await db.Users
            .FromSql($"""SELECT * FROM "AspNetUsers" WHERE "Role" = 'Admin' AND "Active" ORDER BY "Id" FOR UPDATE""")
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        var user = await users.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound();

        var staysAdmin = (request.Role ?? user.Role) == UserRole.Admin && (request.Active ?? user.Active);
        if (!staysAdmin && activeAdmins is [var onlyAdmin] && onlyAdmin == id)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The last active admin cannot be disabled or made an agent.");
        }

        var isBeingDisabled = user.Active && request.Active == false;
        user.Name = request.Name?.Trim() ?? user.Name;
        user.Role = request.Role ?? user.Role;
        user.Active = request.Active ?? user.Active;

        // The new stamp keeps old login cookies invalid even if the user is enabled again.
        var result = isBeingDisabled
            ? await users.UpdateSecurityStampAsync(user)
            : await users.UpdateAsync(user);
        if (!result.Succeeded)
            return UserHasChanged();

        await transaction.CommitAsync(cancellationToken);
        return Ok(ToDetails(user));
    }

    /// <summary>Replaces a forgotten password with a temporary one and logs the user out.</summary>
    [HttpPost("{id:guid}/password-reset")]
    [ProducesResponseType<ResetPasswordResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> ResetPassword(Guid id)
    {
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound();

        var password = await StaffAccounts.ResetPasswordAsync(users, user);
        return password is null ? UserHasChanged() : Ok(new ResetPasswordResponse(password));
    }

    private static UserDetails ToDetails(User user) => new(
        user.Id, user.Name, user.Email!, user.Role, user.Active, user.MustChangePassword);

    private ObjectResult UserHasChanged() => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "The user was changed by someone else at the same moment. Try again.");
}
