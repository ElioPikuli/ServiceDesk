using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.IntegrationTests;

public sealed class UsersTests : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private const string Url = "/api/users";
    private const string Me = "/api/auth/me";

    private readonly DatabaseFixture _database;
    private readonly StaffApi _api;
    private User _adminUser = null!;
    private HttpClient _admin = null!;

    public UsersTests(DatabaseFixture database)
    {
        _database = database;
        _api = new StaffApi(database.ConnectionString);
    }

    // Each test starts with exactly one active user, who is an admin.
    public async Task InitializeAsync()
    {
        await using var db = _database.CreateContext();
        await db.Users.ExecuteUpdateAsync(u => u.SetProperty(x => x.Active, false));
        _adminUser = await _api.CreateUserAsync(UserRole.Admin);
        _admin = await _api.LogInAsync(_adminUser);
    }

    public async Task DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task Admin_creates_an_agent_who_logs_in_with_the_temporary_password()
    {
        var email = NewEmail();

        var response = await _admin.PostAsJsonAsync(Url, new { name = " דנה לביא ", email = $" {email} ", role = "Agent" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var details = created.GetProperty("user");
        Assert.Equal(
            ["id", "name", "email", "role", "active", "mustChangePassword"],
            details.EnumerateObject().Select(p => p.Name));
        Assert.Equal("דנה לביא", details.GetProperty("name").GetString());

        var user = await LoadAsync(details.GetProperty("id").GetGuid());
        Assert.Equal(email, user.Email);
        var agent = await _api.LogInAsync(user, created.GetProperty("temporaryPassword").GetString()!);
        Assert.True((await agent.GetFromJsonAsync<JsonElement>(Me)).GetProperty("mustChangePassword").GetBoolean());
    }

    [Fact]
    public async Task Same_email_is_refused_even_in_other_letter_case_or_at_the_same_moment()
    {
        var email = NewEmail();
        var requests = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            _admin.PostAsJsonAsync(Url, new { name = "כפול", email, role = "Agent" })));
        Assert.Single(requests, r => r.StatusCode == HttpStatusCode.Created);
        foreach (var refused in requests.Where(r => r.StatusCode != HttpStatusCode.Created))
            await AssertInvalidAsync(refused, "email");

        await AssertInvalidAsync(await _admin.PostAsJsonAsync(
            Url, new { name = "כפול", email = email.ToUpperInvariant(), role = "Agent" }), "email");
    }

    [Theory]
    [InlineData("name", " ")]
    [InlineData("name", null)]
    [InlineData("email", "not-an-email")]
    [InlineData("email", "דנה@example.com")]
    [InlineData("role", null)]
    public async Task Invalid_new_user_is_refused(string field, string? value)
    {
        var form = new Dictionary<string, string?> { ["name"] = "שם", ["email"] = NewEmail(), ["role"] = "Agent" };
        form[field] = value;

        await AssertInvalidAsync(await _admin.PostAsJsonAsync(Url, form), field);
    }

    [Fact]
    public async Task Admin_sees_all_users_and_agents_see_only_names_of_active_staff()
    {
        var agent = await _api.CreateUserAsync();
        var disabled = await _api.CreateUserAsync();
        await PatchAsync(disabled.Id, new { active = false });

        var all = await _admin.GetFromJsonAsync<List<JsonElement>>(Url);
        var found = Assert.Single(all!, u => u.GetProperty("id").GetGuid() == disabled.Id);
        Assert.False(found.GetProperty("active").GetBoolean());

        var assignees = await (await _api.LogInAsync(agent)).GetFromJsonAsync<List<JsonElement>>($"{Url}/assignees");
        Assert.All(assignees!, a => Assert.Equal(["id", "name"], a.EnumerateObject().Select(p => p.Name)));
        Assert.Equal(
            new[] { agent.Id, _adminUser.Id }.Order(),
            assignees!.Select(a => a.GetProperty("id").GetGuid()).Order());
    }

    [Fact]
    public async Task Name_and_role_change_while_other_fields_stay()
    {
        var user = await _api.CreateUserAsync();

        var response = await PatchAsync(user.Id, new { name = " שם חדש ", role = "Admin" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = await LoadAsync(user.Id);
        Assert.Equal(("שם חדש", UserRole.Admin, true), (saved.Name, saved.Role, saved.Active));
        Assert.Equal(user.Email, saved.Email);
        await _api.LogInAsync(user);
        await AssertInvalidAsync(await PatchAsync(user.Id, new { name = "  " }), "name");
    }

    [Fact]
    public async Task Disabled_user_is_logged_out_and_old_logins_stay_dead_after_enabling()
    {
        var user = await _api.CreateUserAsync();
        // Sends the cookie by hand, because a real browser would delete it when refused.
        var login = await _api.CreateBrowser().PostAsJsonAsync(
            "/api/auth/login", new { email = user.Email, password = StaffApi.Password });
        var browser = _api.CreateBrowser(keepCookies: false);
        browser.DefaultRequestHeaders.Add(
            "Cookie", string.Join("; ", login.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0])));
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(Me)).StatusCode);

        await PatchAsync(user.Id, new { active = false });
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Me)).StatusCode);

        await PatchAsync(user.Id, new { active = true });
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Me)).StatusCode);
        await _api.LogInAsync(user);
    }

    [Fact]
    public async Task Password_reset_ends_logins_and_locks_and_requires_a_new_password()
    {
        var user = await _api.CreateUserAsync();
        var browser = await _api.LogInAsync(user);
        await using (var db = _database.CreateContext())
        {
            await db.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(
                u => u.SetProperty(x => x.LockoutEnd, DateTimeOffset.UtcNow.AddMinutes(5)));
        }

        var response = await _admin.PostAsync($"{Url}/{user.Id}/password-reset", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Me)).StatusCode);
        var oldPassword = await _api.CreateBrowser().PostAsJsonAsync(
            "/api/auth/login", new { email = user.Email, password = StaffApi.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, oldPassword.StatusCode);
        var temporary = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("temporaryPassword").GetString()!;
        var again = await _api.LogInAsync(user, temporary);
        Assert.True((await again.GetFromJsonAsync<JsonElement>(Me)).GetProperty("mustChangePassword").GetBoolean());
    }

    [Theory]
    [InlineData("""{"active":false}""")]
    [InlineData("""{"role":"Agent"}""")]
    public async Task Last_active_admin_cannot_be_disabled_or_made_an_agent(string change)
    {
        var body = JsonSerializer.Deserialize<JsonElement>(change);
        var second = await _api.CreateUserAsync(UserRole.Admin);

        // While there are two admins, one of them can go.
        Assert.Equal(HttpStatusCode.OK, (await PatchAsync(second.Id, body)).StatusCode);

        var refused = await PatchAsync(_adminUser.Id, body);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);
        var saved = await LoadAsync(_adminUser.Id);
        Assert.Equal((UserRole.Admin, true), (saved.Role, saved.Active));
        Assert.Equal(HttpStatusCode.OK, (await PatchAsync(_adminUser.Id, new { name = "שם אחר" })).StatusCode);
    }

    [Fact]
    public async Task Two_admins_cannot_disable_each_other_at_the_same_moment()
    {
        var second = await _api.CreateUserAsync(UserRole.Admin);
        await using var other = _database.CreateContext();
        await using var transaction = await other.Database.BeginTransactionAsync();
        await other.Users.Where(u => u.Id == _adminUser.Id)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.Active, false));

        // The first admin is being disabled, but that is not saved yet when this request starts.
        var request = PatchAsync(second.Id, new { active = false });
        await _database.WaitUntilARequestIsBlockedAsync();
        await transaction.CommitAsync();

        Assert.Equal(HttpStatusCode.Conflict, (await request).StatusCode);
        Assert.True((await LoadAsync(second.Id)).Active);
    }

    [Fact]
    public async Task Unknown_user_is_not_found()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await PatchAsync(Guid.NewGuid(), new { name = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _admin.PostAsync($"{Url}/{Guid.NewGuid()}/password-reset", null)).StatusCode);
    }

    private static string NewEmail() => $"{Guid.NewGuid()}@example.com";

    private Task<HttpResponseMessage> PatchAsync(Guid id, object body) =>
        _admin.PatchAsJsonAsync($"{Url}/{id}", body);

    private async Task<User> LoadAsync(Guid id)
    {
        await using var db = _database.CreateContext();
        return await db.Users.SingleAsync(u => u.Id == id);
    }

    private static async Task AssertInvalidAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal([field], problem.GetProperty("errors").EnumerateObject().Select(e => e.Name));
    }
}
