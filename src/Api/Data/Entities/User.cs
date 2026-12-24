using Microsoft.AspNetCore.Identity;

namespace ServiceDesk.Api.Data.Entities;

/// <summary>A staff member. Customers have no account.</summary>
public class User : IdentityUser<Guid>
{
    public const int MaxNameLength = 100;

    public required string Name { get; set; }
    public UserRole Role { get; set; }

    /// <summary>Users are disabled, never deleted, so ticket history keeps its authors.</summary>
    public bool Active { get; set; } = true;

    /// <summary>True until the user replaces the temporary password an admin gave them.</summary>
    public bool MustChangePassword { get; set; }
}
