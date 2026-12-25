using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ServiceDesk.Api.Auth;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Users;

/// <summary>Creates accounts and resets passwords, for both the API and the server commands.</summary>
public static class StaffAccounts
{
    /// <returns>The user and their temporary password, or the reason nothing was created.</returns>
    public static async Task<(User? User, string? Password, string? Error)> CreateAsync(
        UserManager<User> users, string name, string email, UserRole role)
    {
        const string emailTaken = "This email is already used.";

        email = email.Trim();
        // The command that creates the first admin has no other check of the email.
        if (!ContactFormats.IsEmail(email))
            return (null, null, "This is not an email address such as name@example.com.");

        var user = new User
        {
            Name = name.Trim(),
            Email = email,
            UserName = email,
            Role = role,
            MustChangePassword = true,
        };
        var password = PasswordRules.CreateTemporary();
        try
        {
            var result = await users.CreateAsync(user, password);
            if (result.Succeeded)
                return (user, password, null);

            return result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateEmail))
                ? (null, null, emailTaken)
                : (null, null, string.Join(" ", result.Errors.Select(e => e.Description)));
        }
        catch (DbUpdateException error)
            when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two requests at the same moment, such as a double click, can both pass the check above.
            return (null, null, emailTaken);
        }
    }

    /// <summary>
    /// Replaces a forgotten password, ends a lock after wrong passwords, and logs the user out everywhere.
    /// </summary>
    /// <returns>The temporary password, or null if the user was changed by someone else meanwhile.</returns>
    public static async Task<string?> ResetPasswordAsync(UserManager<User> users, User user)
    {
        var password = PasswordRules.CreateTemporary();
        user.PasswordHash = users.PasswordHasher.HashPassword(user, password);
        user.MustChangePassword = true;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;

        // Saves the changes above too. The new stamp makes every existing login cookie invalid.
        var result = await users.UpdateSecurityStampAsync(user);
        return result.Succeeded ? password : null;
    }
}
