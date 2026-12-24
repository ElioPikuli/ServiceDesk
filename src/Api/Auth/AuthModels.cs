using System.ComponentModel.DataAnnotations;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Auth;

public class LoginRequest
{
    [Required, MaxLength(TicketLimits.Email), PlainText]
    public string Email { get; init; } = "";

    [Required, MaxLength(PasswordRules.MaxLength)]
    public string Password { get; init; } = "";
}

public class ChangePasswordRequest
{
    [Required, MaxLength(PasswordRules.MaxLength)]
    public string CurrentPassword { get; init; } = "";

    [Required, MinLength(PasswordRules.MinLength), MaxLength(PasswordRules.MaxLength)]
    public string NewPassword { get; init; } = "";
}

/// <summary>The logged-in user, and the token their browser must send with every change.</summary>
public record StaffSession(
    Guid Id, string Name, string Email, UserRole Role, bool MustChangePassword, string CsrfToken);
