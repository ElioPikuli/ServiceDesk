using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using ServiceDesk.Api.Common;

namespace ServiceDesk.IntegrationTests;

public class SafeLoggingTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private const string Url = "/api/public/tickets";

    private static readonly Dictionary<string, string> Form = new()
    {
        ["customerName"] = "private-name",
        ["email"] = "private-email@example.com",
        ["phone"] = "050-7654321",
        ["category"] = "Repair",
        ["subject"] = "private-subject",
        ["description"] = "private-description",
    };

    [Fact]
    public async Task Logs_never_contain_the_token_or_what_the_customer_wrote()
    {
        var logs = new LogRecorder();
        await using var api = CreateApi(database.ConnectionString, logs);
        var client = api.CreateClient();

        var opened = await client.PostAsJsonAsync(Url, Form);
        var token = (await opened.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        await client.GetAsync($"/t/{token}");
        var viewed = await client.GetAsync($"{Url}/{token}");
        var replied = await client.PostAsJsonAsync($"{Url}/{token}/messages", new { body = "private-reply" });
        var invalid = await client.PostAsJsonAsync(Url, new { phone = "private-invalid" });

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.OK, HttpStatusCode.Created, HttpStatusCode.BadRequest],
            new[] { opened, viewed, replied, invalid }.Select(r => r.StatusCode));
        AssertNothingPrivate(logs, token);
    }

    [Fact]
    public async Task Errors_are_logged_without_private_data_or_details_in_the_response()
    {
        var logs = new LogRecorder();
        await using var api = CreateApi("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=private-password", logs);
        var client = api.CreateClient();
        var token = AccessToken.Create();

        var opened = await client.PostAsJsonAsync(Url, Form);
        var viewed = await client.GetAsync($"{Url}/{token}");

        foreach (var response in new[] { opened, viewed })
        {
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.DoesNotContain("Npgsql", await response.Content.ReadAsStringAsync());
        }
        Assert.Contains(logs.Entries, entry => entry.Contains("NpgsqlException"));
        AssertNothingPrivate(logs, token);
    }

    [Fact]
    public async Task Logins_are_logged_without_the_email_or_password()
    {
        var logs = new LogRecorder();
        await using var api = CreateApi(database.ConnectionString, logs);
        var client = api.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { email = "private-email@example.com", password = "private-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        AssertNothingPrivate(logs, AccessToken.Create());
    }

    // Logs more than the app normally does, so the test also covers a raised log level.
    private static WebApplicationFactory<Program> CreateApi(string connectionString, LogRecorder logs) =>
        new ApiFactory(connectionString).WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "Information");
            builder.ConfigureLogging(logging => logging.AddProvider(logs));
        });

    private static void AssertNothingPrivate(LogRecorder logs, string token)
    {
        // Proves that request logs were recorded at all.
        Assert.Contains(logs.Entries, entry => entry.Contains("Executing endpoint"));
        foreach (var secret in new[] { token, "private-", "7654321" })
            Assert.DoesNotContain(logs.Entries, entry => entry.Contains(secret));
    }

    /// <summary>Keeps every log line with its exception and the scopes around it.</summary>
    private sealed class LogRecorder : ILoggerProvider, ISupportExternalScope
    {
        private IExternalScopeProvider _scopes = new LoggerExternalScopeProvider();

        public ConcurrentQueue<string> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => new Recorder(this, categoryName);
        public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;
        public void Dispose() { }

        private sealed class Recorder(LogRecorder owner, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => owner._scopes.Push(state);
            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                var parts = new List<string> { category, formatter(state, exception), $"{exception}" };
                owner._scopes.ForEachScope((scope, list) => list.Add($"{scope}"), parts);
                owner.Entries.Enqueue(string.Join(" | ", parts));
            }
        }
    }
}
