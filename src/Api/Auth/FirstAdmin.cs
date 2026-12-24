using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Auth;

/// <summary>Creates the first admin, who then creates everyone else in the app.</summary>
public static class FirstAdmin
{
    /// <returns>The temporary password, or the reason nothing was created.</returns>
    public static async Task<(string? Password, string? Error)> CreateAsync(
        UserManager<User> users, string email, string name)
    {
        email = email.Trim();
        name = name.Trim();
        if (name.Length is 0 or > User.MaxNameLength)
            return (null, $"The name must have 1 to {User.MaxNameLength} characters.");
        if (await users.Users.AnyAsync(user => user.Role == UserRole.Admin && user.Active))
            return (null, "There is already an active admin, who can create other users.");

        var password = PasswordRules.CreateTemporary();
        var admin = new User
        {
            Name = name,
            Email = email,
            UserName = email,
            Role = UserRole.Admin,
            MustChangePassword = true,
        };
        var result = await users.CreateAsync(admin, password);
        return result.Succeeded
            ? (password, null)
            : (null, string.Join(" ", result.Errors.Select(error => error.Description)));
    }
}
