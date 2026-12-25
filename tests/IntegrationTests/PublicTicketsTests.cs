using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.IntegrationTests;

public sealed class PublicTicketsTests : IClassFixture<DatabaseFixture>, IDisposable
{
    private const string Url = "/api/public/tickets";

    private readonly DatabaseFixture _database;
    private readonly ApiFactory _api;
    private readonly HttpClient _client;

    public PublicTicketsTests(DatabaseFixture database)
    {
        _database = database;
        _api = new ApiFactory(database.ConnectionString);
        _client = _api.CreateClient();
    }

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Customer_opens_a_ticket_and_follows_it_with_the_token()
    {
        var response = await _client.PostAsJsonAsync(Url, Form());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var created = await JsonAsync(response);
        var token = created.GetProperty("token").GetString()!;
        Assert.Equal(43, token.Length);

        var ticket = await JsonAsync(await _client.GetAsync($"{Url}/{token}"));
        Assert.Equal(created.GetProperty("number").GetInt32(), ticket.GetProperty("number").GetInt32());
        Assert.Equal("New", ticket.GetProperty("status").GetString());
        Assert.Equal("Repair", ticket.GetProperty("category").GetString());
        Assert.Equal("ההליכון נעצר", ticket.GetProperty("subject").GetString());
        Assert.Equal("שורה ראשונה\nשורה שנייה", ticket.GetProperty("description").GetString());
    }

    [Fact]
    public async Task Ticket_is_stored_trimmed_and_unanswered_with_only_the_token_hash()
    {
        var form = Form();
        form["customerName"] = "  נועה כהן ";
        var token = (await JsonAsync(await _client.PostAsJsonAsync(Url, form))).GetProperty("token").GetString()!;

        var ticket = await LoadAsync(token);

        Assert.Equal("נועה כהן", ticket.CustomerName);
        Assert.Equal("050-0000000", ticket.Phone);
        Assert.Equal(TicketPriority.Normal, ticket.Priority);
        Assert.Equal(ticket.CreatedAt, ticket.UnansweredSince);
        Assert.Equal(AccessToken.Hash(token), ticket.TokenHash);
    }

    [Theory]
    [InlineData("customerName", null)]
    [InlineData("customerName", "   ")]
    [InlineData("customerName", "two\nlines")]
    [InlineData("email", null)]
    [InlineData("email", "not-an-email")]
    [InlineData("email", "נועה@example.com")]
    [InlineData("email", "noa@דוגמה.com")]
    [InlineData("email", "noa@example")]
    [InlineData("email", "noa cohen@example.com")]
    [InlineData("email", "noa..cohen@example.com")]
    [InlineData("email", ".noa@example.com")]
    [InlineData("email", "noa@@example.com")]
    [InlineData("email", "noa@example..com")]
    [InlineData("email", "noa@-example.com")]
    [InlineData("phone", null)]
    [InlineData("phone", "")]
    [InlineData("phone", "call me")]
    [InlineData("phone", "12345")]
    [InlineData("phone", "050-123456")]
    [InlineData("phone", "050-12345678")]
    [InlineData("phone", "1501234567")]
    [InlineData("phone", "+972501234567")]
    [InlineData("phone", "٠٥٠١٢٣٤٥٦٧")]
    [InlineData("category", null)]
    [InlineData("subject", null)]
    [InlineData("description", null)]
    [InlineData("description", "null \0 character")]
    public async Task Invalid_field_is_refused_and_named(string field, string? value)
    {
        var form = Form();
        form[field] = value;

        await AssertInvalidAsync(await _client.PostAsJsonAsync(Url, form), field);
    }

    [Theory]
    [InlineData("phone", "0501234567")]
    [InlineData("phone", "050-123-4567")]
    [InlineData("phone", "(050) 123 4567")]
    [InlineData("email", "noa.cohen+shop@mail.example.co.il")]
    [InlineData("email", "o'brien_1@example.museum")]
    public async Task Usual_ways_to_write_contact_details_are_accepted(string field, string value)
    {
        var form = Form();
        form[field] = value;

        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync(Url, form)).StatusCode);
    }

    [Theory]
    [InlineData("phone", " ")]
    [InlineData("phone", "0")]
    [InlineData("email", "a")]
    [InlineData("email", "a.")]
    [InlineData("email", "a@a-")]
    public async Task Very_long_contact_details_are_refused_quickly(string field, string repeated)
    {
        var form = Form();
        form[field] = string.Concat(Enumerable.Repeat(repeated, 50_000 / repeated.Length)) + "!";
        var watch = System.Diagnostics.Stopwatch.StartNew();

        var response = await _client.PostAsJsonAsync(Url, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1), $"Took {watch.Elapsed}.");
    }

    [Theory]
    [InlineData("customerName", TicketLimits.CustomerName)]
    [InlineData("subject", TicketLimits.Subject)]
    [InlineData("description", TicketLimits.Description)]
    public async Task Text_is_accepted_up_to_its_limit(string field, int limit)
    {
        var form = Form();
        form[field] = new string('א', limit);
        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync(Url, form)).StatusCode);

        form[field] = new string('א', limit + 1);
        await AssertInvalidAsync(await _client.PostAsJsonAsync(Url, form), field);
    }

    [Theory]
    [InlineData("\"NoSuchCategory\"")]
    [InlineData("\"99\"")]
    [InlineData("0")]
    [InlineData("99")]
    public async Task Unknown_category_is_refused_without_revealing_type_names(string category)
    {
        var json = JsonSerializer.Serialize(Form()).Replace("\"Repair\"", category);

        var response = await _client.PostAsync(Url, new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("ServiceDesk.Api", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("""{"subject":"\ud800"}""")]
    public async Task Broken_json_is_a_client_error(string json)
    {
        var response = await _client.PostAsync(Url, new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Customer_cannot_set_staff_fields()
    {
        var form = Form();
        form["priority"] = "High";
        form["status"] = "Closed";
        var token = (await JsonAsync(await _client.PostAsJsonAsync(Url, form))).GetProperty("token").GetString()!;

        var ticket = await LoadAsync(token);

        Assert.Equal(TicketPriority.Normal, ticket.Priority);
        Assert.Equal(TicketStatus.New, ticket.Status);
    }

    [Fact]
    public async Task Internal_notes_and_private_details_never_reach_the_customer()
    {
        var token = await SaveTicketAsync(TicketStatus.WaitingForCustomer, withStaffMessages: true);

        var viewed = await _client.GetStringAsync($"{Url}/{token}");
        var reply = await _client.PostAsJsonAsync($"{Url}/{token}/messages", new { body = "תודה" });
        var replied = await reply.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Created, reply.StatusCode);
        foreach (var json in new[] { viewed, replied })
        {
            using var document = JsonDocument.Parse(json);
            // Compared as an exact list, so a field added later fails here until someone checks it.
            Assert.Equal(
                ["number", "status", "category", "subject", "description", "createdAt", "messages"],
                document.RootElement.EnumerateObject().Select(p => p.Name));
            var messages = document.RootElement.GetProperty("messages").EnumerateArray().ToList();
            Assert.All(messages, m => Assert.Equal(
                ["authorType", "body", "createdAt"], m.EnumerateObject().Select(p => p.Name)));
            Assert.Equal("public answer", messages[0].GetProperty("body").GetString());
            Assert.DoesNotContain(messages, m => m.GetProperty("body").GetString() == "secret note");
        }
        Assert.Equal(1, JsonDocument.Parse(viewed).RootElement.GetProperty("messages").GetArrayLength());
        Assert.Equal(2, JsonDocument.Parse(replied).RootElement.GetProperty("messages").GetArrayLength());
    }

    [Fact]
    public async Task Reply_to_a_waiting_ticket_moves_it_to_in_progress()
    {
        var token = await SaveTicketAsync(TicketStatus.WaitingForCustomer);

        var response = await _client.PostAsJsonAsync($"{Url}/{token}/messages", new { body = " E05 " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("InProgress", (await JsonAsync(response)).GetProperty("status").GetString());
        var ticket = await LoadAsync(token);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.NotNull(ticket.UnansweredSince);
        Assert.Equal("E05", Assert.Single(ticket.Messages).Body);
        Assert.Null(Assert.Single(ticket.Events).ActorId);
    }

    [Fact]
    public async Task Reply_to_a_closed_ticket_is_refused_and_changes_nothing()
    {
        var token = await SaveTicketAsync(TicketStatus.Closed);

        var response = await _client.PostAsJsonAsync($"{Url}/{token}/messages", new { body = "שלום" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Empty((await LoadAsync(token)).Messages);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"{Url}/{token}")).StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  \n ")]
    public async Task Empty_reply_is_refused(string? body)
    {
        var token = await SaveTicketAsync(TicketStatus.New);

        await AssertInvalidAsync(await _client.PostAsJsonAsync($"{Url}/{token}/messages", new { body }), "body");
    }

    [Fact]
    public async Task Unknown_token_and_ticket_number_give_not_found()
    {
        var token = await SaveTicketAsync(TicketStatus.New);
        var number = (await LoadAsync(token)).Number;

        foreach (var wrong in new[] { AccessToken.Create(), number.ToString(), token + "x" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{wrong}")).StatusCode);
            var reply = await _client.PostAsJsonAsync($"{Url}/{wrong}/messages", new { body = "שלום" });
            Assert.Equal(HttpStatusCode.NotFound, reply.StatusCode);
        }
    }

    [Fact]
    public async Task Replies_sent_at_the_same_moment_are_all_saved()
    {
        var token = await SaveTicketAsync(TicketStatus.WaitingForCustomer);

        var responses = await Task.WhenAll(Enumerable.Range(1, 8).Select(i =>
            _client.PostAsJsonAsync($"{Url}/{token}/messages", new { body = $"הודעה {i}" })));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var ticket = await LoadAsync(token);
        Assert.Equal(8, ticket.Messages.Count);
        Assert.Single(ticket.Events);
    }

    [Fact]
    public async Task Oversized_request_is_refused_as_too_large()
    {
        // The in-memory server does not enforce size limits, so this uses the real one.
        await using var api = new ApiFactory(_database.ConnectionString);
        api.UseKestrel(0);
        var form = Form();
        form["description"] = new string('a', 70_000);

        var response = await api.CreateClient().PostAsJsonAsync(Url, form);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private static Dictionary<string, string?> Form() => new()
    {
        ["customerName"] = "נועה כהן",
        ["email"] = "noa@example.com",
        ["phone"] = "050-0000000",
        ["category"] = "Repair",
        ["subject"] = "ההליכון נעצר",
        ["description"] = "שורה ראשונה\nשורה שנייה",
    };

    private async Task<string> SaveTicketAsync(TicketStatus status, bool withStaffMessages = false)
    {
        var token = AccessToken.Create();
        var now = DateTimeOffset.UtcNow;
        var ticket = new Ticket
        {
            TokenHash = AccessToken.Hash(token),
            CustomerName = "לקוח בדיקה",
            Email = "customer@example.com",
            Phone = "050-0000000",
            Subject = "נושא",
            Description = "תיאור",
            Status = status,
            CreatedAt = now,
            UpdatedAt = now,
            ClosedAt = status == TicketStatus.Closed ? now : null,
        };
        await using var db = _database.CreateContext();
        if (withStaffMessages)
        {
            var email = $"{Guid.NewGuid()}@example.com";
            var agent = new User { Name = "Secret Agent", Email = email, NormalizedEmail = email.ToUpperInvariant() };
            db.Users.Add(agent);
            await db.SaveChangesAsync();
            ticket.Messages.Add(StaffMessage(agent, "public answer", isInternal: false, now));
            ticket.Messages.Add(StaffMessage(agent, "secret note", isInternal: true, now));
        }
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();
        return token;
    }

    private static Message StaffMessage(User agent, string body, bool isInternal, DateTimeOffset now) => new()
    {
        AuthorType = AuthorType.Agent,
        AuthorId = agent.Id,
        Body = body,
        IsInternal = isInternal,
        CreatedAt = now,
    };

    private async Task<Ticket> LoadAsync(string token)
    {
        await using var db = _database.CreateContext();
        var hash = AccessToken.Hash(token);
        return await db.Tickets.Include(t => t.Messages).Include(t => t.Events)
            .SingleAsync(t => t.TokenHash == hash);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task AssertInvalidAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal([field], problem.GetProperty("errors").EnumerateObject().Select(e => e.Name));
    }
}
