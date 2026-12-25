using System.ComponentModel.DataAnnotations;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Users;

/// <summary>What an admin sees about a staff user.</summary>
public record UserDetails(
    Guid Id, string Name, string Email, UserRole Role, bool Active, bool MustChangePassword);

public class CreateUserRequest
{
    [Required, MaxLength(User.MaxNameLength), PlainText]
    public string Name { get; init; } = "";

    [Required, MaxLength(TicketLimits.Email), PlainText, EmailAddress]
    public string Email { get; init; } = "";

    [Required]
    public UserRole? Role { get; init; }
}

/// <summary>Fields that are left out stay as they are.</summary>
public class UpdateUserRequest
{
    [MaxLength(User.MaxNameLength), PlainText]
    [RegularExpression(@".*\S.*", ErrorMessage = "The {0} field must not be empty.")]
    public string? Name { get; init; }

    public UserRole? Role { get; init; }

    /// <summary>False disables the user and logs them out at once.</summary>
    public bool? Active { get; init; }
}

/// <summary>The temporary password is shown only in this response.</summary>
public record CreateUserResponse(UserDetails User, string TemporaryPassword);

/// <summary>The temporary password is shown only in this response.</summary>
public record ResetPasswordResponse(string TemporaryPassword);
