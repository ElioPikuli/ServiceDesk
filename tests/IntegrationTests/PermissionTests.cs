using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.IntegrationTests;

/// <summary>Tries every endpoint as every kind of visitor.</summary>
public sealed class PermissionTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>, IDisposable
{
    private const string New = "a new password";

    // The expected status for: anonymous, customer with a link, agent, admin.
    // {token} is the visitor's own link token. Only the customer has a real one.
    private static readonly Dictionary<string, (string Method, string Path, object? Body, int[] Expected)> Endpoints = new()
    {
        ["PublicTickets.Open"] = ("POST", "/api/public/tickets", NewTicketForm(), [201, 201, 201, 201]),
        ["PublicTickets.Get"] = ("GET", "/api/public/tickets/{token}", null, [404, 200, 404, 404]),
        ["PublicTickets.Reply"] = ("POST", "/api/public/tickets/{token}/messages", new { body = "x" }, [404, 201, 404, 404]),

        ["Auth.Login"] = ("POST", "/api/auth/login", new { email = "nobody@example.com", password = "x" }, [401, 401, 401, 401]),
        ["Auth.Me"] = ("GET", "/api/auth/me", null, [401, 401, 200, 200]),
        ["Auth.Logout"] = ("POST", "/api/auth/logout", null, [401, 401, 204, 204]),
        ["Auth.ChangePassword"] = ("POST", "/api/auth/password",
            new { currentPassword = StaffApi.Password, newPassword = New }, [401, 401, 200, 200]),

        ["Tickets.List"] = ("GET", "/api/tickets", null, [401, 401, 200, 200]),
        ["Tickets.Get"] = ("GET", "/api/tickets/{ticket}", null, [401, 401, 200, 200]),
        ["Tickets.Update"] = ("PATCH", "/api/tickets/{ticket}", new { priority = "High" }, [401, 401, 200, 200]),
        ["Tickets.AddMessage"] = ("POST", "/api/tickets/{ticket}/messages", new { body = "x" }, [401, 401, 201, 201]),
        ["Tickets.ReplaceLink"] = ("POST", "/api/tickets/{ticket}/link", new { }, [401, 401, 201, 201]),
        ["Tickets.Delete"] = ("DELETE", "/api/tickets/{ticket}", null, [401, 401, 403, 204]),

        ["Assignees.List"] = ("GET", "/api/users/assignees", null, [401, 401, 200, 200]),
        ["Users.List"] = ("GET", "/api/users", null, [401, 401, 403, 200]),
        ["Users.Create"] = ("POST", "/api/users",
            new { name = "x", email = "created@example.com", role = "Agent" }, [401, 401, 403, 201]),
        ["Users.Update"] = ("PATCH", "/api/users/{user}", new { name = "x" }, [401, 401, 403, 200]),
        ["Users.ResetPassword"] = ("POST", "/api/users/{user}/password-reset", null, [401, 401, 403, 200]),
    };

    public static TheoryData<string> EndpointNames => [.. Endpoints.Keys];

    private readonly StaffApi _api = new(database.ConnectionString);

    public void Dispose() => _api.Dispose();

    [Fact]
    public void Every_endpoint_is_in_the_table()
    {
        using var api = new ApiFactory(database.ConnectionString);
        var actions = api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Select(e => e.Metadata.GetMetadata<ControllerActionDescriptor>())
            .OfType<ControllerActionDescriptor>()
            .Select(a => $"{a.ControllerName}.{a.ActionName}");

        Assert.Equal(Endpoints.Keys.Order(), actions.Order());
    }

    [Theory]
    [MemberData(nameof(EndpointNames))]
    public async Task Each_visitor_gets_the_expected_answer(string endpoint)
    {
        var (method, path, body, expected) = Endpoints[endpoint];

        var actual = new List<int>();
        foreach (var visitor in new[] { "anonymous", "customer", "agent", "admin" })
        {
            // Everyone gets a fresh ticket and user, so one visitor cannot affect the next.
            var token = AccessToken.Create();
            var ticket = await SaveTicketAsync(token);
            var user = await _api.CreateUserAsync();
            var client = visitor switch
            {
                "agent" => await _api.LogInAsync(await _api.CreateUserAsync()),
                "admin" => await _api.LogInAsync(await _api.CreateUserAsync(UserRole.Admin)),
                _ => _api.CreateBrowser(),
            };
            if (visitor == "customer")
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new HttpRequestMessage(new HttpMethod(method), path
                .Replace("{token}", visitor == "customer" ? token : AccessToken.Create())
                .Replace("{ticket}", ticket.Id.ToString())
                .Replace("{user}", user.Id.ToString()));
            if (body is not null)
                request.Content = JsonContent.Create(WithVersion(body, ticket.Version));
            actual.Add((int)(await client.SendAsync(request)).StatusCode);
        }

        Assert.Equal(expected, actual);
    }

    private static object NewTicketForm() => new
    {
        customerName = "x", email = "x@example.com", phone = "050-0000000",
        category = "Other", subject = "x", description = "x",
    };

    // Staff changes to a ticket need its version. Other endpoints ignore it.
    private static Dictionary<string, object?> WithVersion(object body, uint version)
    {
        var fields = body.GetType().GetProperties().ToDictionary(p => p.Name, p => p.GetValue(body));
        fields["version"] = version;
        return fields;
    }

    private async Task<Ticket> SaveTicketAsync(string token)
    {
        var now = DateTimeOffset.UtcNow;
        var ticket = new Ticket
        {
            TokenHash = AccessToken.Hash(token),
            CustomerName = "לקוח בדיקה",
            Email = "customer@example.com",
            Phone = "050-0000000",
            Subject = "נושא",
            Description = "תיאור",
            CreatedAt = now,
            UpdatedAt = now,
            UnansweredSince = now,
        };
        await using var db = database.CreateContext();
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();
        return ticket;
    }
}
