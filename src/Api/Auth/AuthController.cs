using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Auth;

[ApiController]
[Route("api/auth")]
[AllowTemporaryPassword]
[RequestSizeLimit(4 * 1024)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthController(
    UserManager<User> users, SignInManager<User> signIn, IAntiforgery antiforgery) : ControllerBase
{
    private static readonly User NoUser = new() { Name = "" };
    private static readonly string NoUserHash =
        new PasswordHasher<User>().HashPassword(NoUser, PasswordRules.CreateTemporary());

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimits.Password)]
    [ProducesResponseType<StaffSession>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || await users.IsLockedOutAsync(user))
        {
            // Takes as long as a real check, so timing doesn't reveal which emails exist.
            users.PasswordHasher.VerifyHashedPassword(NoUser, NoUserHash, request.Password);
            return LoginRefused();
        }

        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded || !user.Active)
            return LoginRefused();

        await signIn.SignInAsync(user, isPersistent: false);
        return Ok(CreateSession(user));
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return NoContent();
    }

    [HttpGet("me")]
    [ProducesResponseType<StaffSession>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<IActionResult> Me() => Ok(CreateSession(await CurrentUserAsync()));

    /// <summary>Replaces the user's password and logs them out everywhere else.</summary>
    [HttpPost("password")]
    [EnableRateLimiting(RateLimits.Password)]
    [ProducesResponseType<StaffSession>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (request.NewPassword == request.CurrentPassword)
        {
            ModelState.AddModelError("newPassword", "The new password must be different from the current one.");
            return ValidationProblem();
        }

        var user = await CurrentUserAsync();
        // Saved together with the new password, and not saved at all if the change is refused.
        user.MustChangePassword = false;
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                var field = error.Code == nameof(IdentityErrorDescriber.PasswordMismatch)
                    ? "currentPassword"
                    : "newPassword";
                ModelState.AddModelError(field, error.Description);
            }
            return ValidationProblem();
        }

        // The change made every existing cookie invalid, including this browser's.
        await signIn.SignInAsync(user, isPersistent: false);
        return Ok(CreateSession(user));
    }

    // One answer for every reason, so it doesn't reveal which emails exist.
    private ObjectResult LoginRefused() => Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "The email or password is wrong, or the account is not available.");

    private async Task<User> CurrentUserAsync() =>
        await users.GetUserAsync(User) ?? throw new InvalidOperationException("The logged-in user was not found.");

    private StaffSession CreateSession(User user) => new(
        user.Id, user.Name, user.Email!, user.Role, user.MustChangePassword,
        antiforgery.GetAndStoreTokens(HttpContext).RequestToken!);
}
