using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServiceDesk.Api.Data.Entities;
using ServiceDesk.Api.Users;

namespace ServiceDesk.IntegrationTests;

public sealed class StaffCommandsTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>, IDisposable
{
    private readonly StaffApi _api = new(database.ConnectionString);

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Creates_one_admin_who_must_replace_the_temporary_password()
    {
        foreach (var (email, name) in new[] { ("", "מנהלת"), ("not-an-email", "מנהלת"), ("מיכל@example.com", "מנהלת"), ("a@example.com", " ") })
        {
            var invalid = await CreateAsync(email, name);
            Assert.Null(invalid.Password);
            Assert.NotNull(invalid.Error);
        }

        var (password, error) = await CreateAsync("admin@example.com", "מיכל אדמון");

        Assert.Null(error);
        Assert.Equal(16, password!.Length);
        await using var db = database.CreateContext();
        var admin = await db.Users.SingleAsync();
        Assert.Equal(UserRole.Admin, admin.Role);
        Assert.True(admin.MustChangePassword);
        Assert.DoesNotContain(password, admin.PasswordHash);
        await _api.LogInAsync(admin, password);

        Assert.Null((await CreateAsync("second@example.com", "מנהל נוסף")).Password);
        Assert.Equal(1, await db.Users.CountAsync());
        await db.Users.ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Resets_the_password_of_an_active_user_only()
    {
        var user = await _api.CreateUserAsync(UserRole.Admin);
        var disabled = await _api.CreateUserAsync();
        await using var db = database.CreateContext();
        await db.Users.Where(u => u.Id == disabled.Id)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.Active, false));

        Assert.Null((await RunAsync(users => StaffCommands.ResetPasswordAsync(users, "nobody@example.com"))).Password);
        Assert.Null((await RunAsync(users => StaffCommands.ResetPasswordAsync(users, disabled.Email!))).Password);

        var (password, error) = await RunAsync(users => StaffCommands.ResetPasswordAsync(users, $" {user.Email} "));

        Assert.Null(error);
        await _api.LogInAsync(user, password!);
        Assert.True((await db.Users.SingleAsync(u => u.Id == user.Id)).MustChangePassword);

        // The tests in this class share a database, and each needs it empty.
        await db.Users.ExecuteDeleteAsync();
    }

    private Task<(string? Password, string? Error)> CreateAsync(string email, string name) =>
        RunAsync(users => StaffCommands.CreateFirstAdminAsync(users, email, name));

    private async Task<(string? Password, string? Error)> RunAsync(
        Func<UserManager<User>, Task<(string? Password, string? Error)>> command)
    {
        await using var scope = _api.Services.CreateAsyncScope();
        return await command(scope.ServiceProvider.GetRequiredService<UserManager<User>>());
    }
}
