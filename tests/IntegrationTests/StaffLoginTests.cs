using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.IntegrationTests;

public sealed class StaffLoginTests : IClassFixture<DatabaseFixture>, IDisposable
{
    private const string Login = "/api/auth/login";
    private const string Logout = "/api/auth/logout";
    private const string Me = "/api/auth/me";
    private const string ChangePassword = "/api/auth/password";
    private const string Probe = "/test/probe";
    private const string NewPassword = "another long password";

    private readonly DatabaseFixture _database;
    private readonly StaffApi _api;

    public StaffLoginTests(DatabaseFixture database)
    {
        _database = database;
        _api = new StaffApi(database.ConnectionString);
    }

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Login_returns_the_user_and_a_protected_cookie()
    {
        var user = await _api.CreateUserAsync(UserRole.Admin);
        var browser = _api.CreateBrowser();

        var response = await browser.PostAsJsonAsync(
            Login, new { email = $" {user.Email!.ToUpperInvariant()} ", password = StaffApi.Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("servicedesk-login="));
        Assert.Contains("; secure", cookie);
        Assert.Contains("; httponly", cookie);
        Assert.Contains("; samesite=strict", cookie);
        Assert.DoesNotContain("expires", cookie);

        var session = await browser.GetFromJsonAsync<JsonElement>(Me);
        Assert.Equal(
            ["id", "name", "email", "role", "mustChangePassword", "csrfToken"],
            session.EnumerateObject().Select(p => p.Name));
        Assert.Equal(user.Id, session.GetProperty("id").GetGuid());
        Assert.Equal("Admin", session.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Every_refused_login_gets_the_same_answer()
    {
        var user = await _api.CreateUserAsync();
        var disabled = await _api.CreateUserAsync();
        await SetAsync(disabled, u => u.Active = false);
        var browser = _api.CreateBrowser();

        var answers = new List<string>();
        foreach (var (email, password) in new[]
        {
            (user.Email, "wrong password"),
            ("nobody@example.com", StaffApi.Password),
            (disabled.Email, StaffApi.Password),
        })
        {
            var response = await browser.PostAsJsonAsync(Login, new { email, password });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            answers.Add((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString()!);
        }

        Assert.Single(answers.Distinct());
    }

    [Fact]
    public async Task Ten_wrong_passwords_lock_the_account_for_every_address()
    {
        var user = await _api.CreateUserAsync();
        var attacker = _api.CreateBrowser("203.0.113.66");
        for (var i = 0; i < 10; i++)
            await attacker.PostAsJsonAsync(Login, new { email = user.Email, password = "wrong password" });

        var response = await _api.CreateBrowser("203.0.113.7")
            .PostAsJsonAsync(Login, new { email = user.Email, password = StaffApi.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        // Once the lock ends, the right password works again.
        await SetAsync(user, u => u.LockoutEnd = DateTimeOffset.UtcNow.AddSeconds(-1));
        await _api.LogInAsync(user);
    }

    [Fact]
    public async Task Login_form_posted_by_another_website_is_refused()
    {
        var user = await _api.CreateUserAsync();
        var form = new FormUrlEncodedContent(
            new Dictionary<string, string> { ["email"] = user.Email!, ["password"] = StaffApi.Password });

        var response = await _api.CreateBrowser().PostAsync(Login, form);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", Me)]
    [InlineData("POST", Logout)]
    [InlineData("POST", ChangePassword)]
    [InlineData("GET", Probe)]
    [InlineData("POST", Probe)]
    public async Task Staff_endpoints_refuse_anonymous_requests(string method, string url)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST")
            request.Content = JsonContent.Create(new { });

        var response = await _api.CreateBrowser().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public void Only_the_listed_endpoints_work_without_a_login()
    {
        using var api = new ApiFactory(_database.ConnectionString);
        var actions = api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is not null).ToList();

        Assert.All(actions, e => Assert.NotNull(e.Metadata.GetMetadata<IAuthorizeData>()));
        Assert.Equal(
            ["Auth.Login", "PublicTickets.Get", "PublicTickets.Open", "PublicTickets.Reply"],
            actions.Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
                .Select(e => e.Metadata.GetMetadata<ControllerActionDescriptor>()!)
                .Select(a => $"{a.ControllerName}.{a.ActionName}").Order());
    }

    [Fact]
    public async Task Disabled_agent_loses_access_on_the_next_request()
    {
        var user = await _api.CreateUserAsync();
        var browser = await _api.LogInAsync(user);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.GetAsync(Probe)).StatusCode);

        await SetAsync(user, u => u.Active = false);

        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Probe)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Me)).StatusCode);
    }

    [Fact]
    public async Task Role_change_takes_effect_on_the_next_request()
    {
        var user = await _api.CreateUserAsync(UserRole.Admin);
        var browser = await _api.LogInAsync(user);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.GetAsync($"{Probe}/admin")).StatusCode);

        await SetAsync(user, u => u.Role = UserRole.Agent);

        Assert.Equal(HttpStatusCode.Forbidden, (await browser.GetAsync($"{Probe}/admin")).StatusCode);
    }

    [Fact]
    public async Task Temporary_password_must_be_replaced_before_anything_else()
    {
        var user = await _api.CreateUserAsync(mustChangePassword: true);
        var browser = await _api.LogInAsync(user);
        Assert.True((await browser.GetFromJsonAsync<JsonElement>(Me)).GetProperty("mustChangePassword").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.GetAsync(Probe)).StatusCode);

        var changed = await browser.PostAsJsonAsync(
            ChangePassword, new { currentPassword = StaffApi.Password, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.GetAsync(Probe)).StatusCode);
        // The CSRF token from before the change still works, so open pages keep working.
        Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsync(Probe, null)).StatusCode);
        await _api.LogInAsync(user, NewPassword);
    }

    [Theory]
    [InlineData("wrong password", NewPassword, "currentPassword")]
    [InlineData(StaffApi.Password, "too short", "newPassword")]
    [InlineData(StaffApi.Password, StaffApi.Password, "newPassword")]
    [InlineData(StaffApi.Password, null, "newPassword")]
    public async Task Refused_password_change_keeps_the_temporary_password(string current, string? next, string field)
    {
        var user = await _api.CreateUserAsync(mustChangePassword: true);
        var browser = await _api.LogInAsync(user);

        var response = await browser.PostAsJsonAsync(
            ChangePassword, new { currentPassword = current, newPassword = next });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal([field], problem.GetProperty("errors").EnumerateObject().Select(e => e.Name));
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.GetAsync(Probe)).StatusCode);
        await _api.LogInAsync(user);
    }

    [Fact]
    public async Task Password_change_logs_out_other_browsers()
    {
        var user = await _api.CreateUserAsync();
        var here = await _api.LogInAsync(user);
        var elsewhere = await _api.LogInAsync(user);

        await here.PostAsJsonAsync(
            ChangePassword, new { currentPassword = StaffApi.Password, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.OK, (await here.GetAsync(Me)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await elsewhere.GetAsync(Me)).StatusCode);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task Changes_need_the_csrf_token_of_the_same_user(string method)
    {
        var browser = await _api.LogInAsync(await _api.CreateUserAsync());
        var other = await _api.LogInAsync(await _api.CreateUserAsync());
        var otherToken = other.DefaultRequestHeaders.GetValues("X-CSRF-Token").Single();
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync());

        browser.DefaultRequestHeaders.Remove("X-CSRF-Token");
        Assert.Equal(HttpStatusCode.BadRequest, await SendAsync());
        Assert.Equal(HttpStatusCode.NoContent, (await browser.GetAsync(Probe)).StatusCode);

        browser.DefaultRequestHeaders.Add("X-CSRF-Token", otherToken);
        Assert.Equal(HttpStatusCode.BadRequest, await SendAsync());

        async Task<HttpStatusCode> SendAsync() =>
            (await browser.SendAsync(new HttpRequestMessage(new HttpMethod(method), Probe))).StatusCode;
    }

    [Fact]
    public async Task Logout_needs_the_csrf_token_and_ends_the_session()
    {
        var browser = await _api.LogInAsync(await _api.CreateUserAsync());
        var token = browser.DefaultRequestHeaders.GetValues("X-CSRF-Token").Single();

        browser.DefaultRequestHeaders.Remove("X-CSRF-Token");
        var refused = await browser.PostAsync(Logout, null);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(Me)).StatusCode);

        browser.DefaultRequestHeaders.Add("X-CSRF-Token", token);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsync(Logout, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Me)).StatusCode);
    }

    [Fact]
    public async Task Login_survives_a_restart_of_the_app()
    {
        var user = await _api.CreateUserAsync();
        var login = await _api.CreateBrowser().PostAsJsonAsync(
            Login, new { email = user.Email, password = StaffApi.Password });
        var cookies = login.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]);

        using var restarted = new StaffApi(_database.ConnectionString);
        var browser = restarted.CreateBrowser(keepCookies: false);
        browser.DefaultRequestHeaders.Add("Cookie", string.Join("; ", cookies));

        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(Me)).StatusCode);
    }

    private async Task SetAsync(User user, Action<User> change)
    {
        await using var db = _database.CreateContext();
        change(await db.Users.SingleAsync(u => u.Id == user.Id));
        await db.SaveChangesAsync();
    }
}
