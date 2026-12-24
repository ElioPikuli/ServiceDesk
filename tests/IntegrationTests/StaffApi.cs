using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.IntegrationTests;

/// <summary>The API with a test-only staff endpoint, and helpers to create and log in users.</summary>
public class StaffApi(string connectionString) : ApiFactory(connectionString)
{
    public const string Password = "correct horse battery";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureServices(services =>
            services.AddControllers().AddApplicationPart(typeof(ProbeController).Assembly));
    }

    /// <summary>A browser-like client: it keeps cookies and uses HTTPS, which the cookies need.</summary>
    public HttpClient CreateBrowser(string address = "203.0.113.1", bool keepCookies = true)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = keepCookies,
        });
        client.DefaultRequestHeaders.Add(AddressHeader, address);
        return client;
    }

    public async Task<User> CreateUserAsync(UserRole role = UserRole.Agent, bool mustChangePassword = false)
    {
        var email = $"{Guid.NewGuid()}@example.com";
        var user = new User
        {
            Name = "נציג בדיקה",
            Email = email,
            UserName = email,
            Role = role,
            MustChangePassword = mustChangePassword,
        };
        await using var scope = Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<UserManager<User>>().CreateAsync(user, Password);
        Assert.True(result.Succeeded, string.Join(" ", result.Errors.Select(e => e.Description)));
        return user;
    }

    /// <summary>Logs in and sends the CSRF token with later requests, as the front end will.</summary>
    public async Task<HttpClient> LogInAsync(User user, string password = Password)
    {
        var browser = CreateBrowser();
        var response = await browser.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password });
        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<JsonElement>();
        browser.DefaultRequestHeaders.Add("X-CSRF-Token", session.GetProperty("csrfToken").GetString());
        return browser;
    }
}
