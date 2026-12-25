using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Users;

/// <summary>
/// Commands for someone with access to the server, for when nobody can log in as an admin:
/// --create-admin EMAIL NAME, and --reset-password EMAIL.
/// </summary>
public static class StaffCommands
{
    /// <returns>False if the arguments contain none of these commands.</returns>
    public static async Task<bool> TryRunAsync(IServiceProvider services, string[] args)
    {
        var create = Array.IndexOf(args, "--create-admin");
        var reset = Array.IndexOf(args, "--reset-password");
        if (create < 0 && reset < 0)
            return false;

        await using var scope = services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var (password, error) = create >= 0
            ? await CreateFirstAdminAsync(
                users, args.ElementAtOrDefault(create + 1) ?? "", string.Join(' ', args.Skip(create + 2)))
            : await ResetPasswordAsync(users, args.ElementAtOrDefault(reset + 1) ?? "");

        Console.WriteLine(error ?? $"Done. Temporary password, shown only now: {password}");
        Environment.ExitCode = error is null ? 0 : 1;
        return true;
    }

    /// <summary>Creates the first admin, who then creates everyone else in the app.</summary>
    /// <returns>The temporary password, or the reason nothing was created.</returns>
    public static async Task<(string? Password, string? Error)> CreateFirstAdminAsync(
        UserManager<User> users, string email, string name)
    {
        if (name.Trim().Length is 0 or > User.MaxNameLength)
            return (null, $"The name must have 1 to {User.MaxNameLength} characters.");
        if (await users.Users.AnyAsync(user => user.Role == UserRole.Admin && user.Active))
            return (null, "There is already an active admin, who can create other users.");

        var (_, password, error) = await StaffAccounts.CreateAsync(users, name, email, UserRole.Admin);
        return (password, error);
    }

    /// <summary>The way back in when the only admin has forgotten their password.</summary>
    /// <returns>The temporary password, or the reason nothing was changed.</returns>
    public static async Task<(string? Password, string? Error)> ResetPasswordAsync(
        UserManager<User> users, string email)
    {
        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null)
            return (null, "There is no user with this email.");
        if (!user.Active)
            return (null, "This user is disabled. An admin must enable them first.");

        var password = await StaffAccounts.ResetPasswordAsync(users, user);
        return password is null
            ? (null, "The user was changed at the same moment. Try again.")
            : (password, null);
    }
}
