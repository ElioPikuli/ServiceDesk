using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServiceDesk.Api.Auth;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.IntegrationTests;

public sealed class FirstAdminTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>, IDisposable
{
    private readonly StaffApi _api = new(database.ConnectionString);

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Creates_one_admin_who_must_replace_the_temporary_password()
    {
        foreach (var (email, name) in new[] { ("", "מנהלת"), ("not-an-email", "מנהלת"), ("a@example.com", " ") })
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
    }

    private async Task<(string? Password, string? Error)> CreateAsync(string email, string name)
    {
        await using var scope = _api.Services.CreateAsyncScope();
        return await FirstAdmin.CreateAsync(
            scope.ServiceProvider.GetRequiredService<UserManager<User>>(), email, name);
    }
}
