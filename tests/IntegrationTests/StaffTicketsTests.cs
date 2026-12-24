using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.IntegrationTests;

public sealed class StaffTicketsTests : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private const string Url = "/api/tickets";
    private const string PublicUrl = "/api/public/tickets";
    private static readonly DateTimeOffset Opened = DateTimeOffset.UtcNow.AddDays(-10);

    private readonly DatabaseFixture _database;
    private readonly StaffApi _api;
    private User _agent = null!;
    private HttpClient _browser = null!;

    public StaffTicketsTests(DatabaseFixture database)
    {
        _database = database;
        _api = new StaffApi(database.ConnectionString);
    }

    public async Task InitializeAsync()
    {
        _agent = await _api.CreateUserAsync();
        _browser = await _api.LogInAsync(_agent);
    }

    public async Task DisposeAsync() => await _api.DisposeAsync();

    // ---- List ----

    [Fact]
    public async Task List_shows_the_longest_waiting_customer_first_and_answered_tickets_last()
    {
        var marker = NewMarker();
        await SaveAsync(marker + " answered long ago", t => (t.UnansweredSince, t.UpdatedAt) = (null, Opened));
        await SaveAsync(marker + " waiting 1 day", t => t.UnansweredSince = Opened.AddDays(9));
        await SaveAsync(marker + " answered lately", t => (t.UnansweredSince, t.UpdatedAt) = (null, Opened.AddDays(5)));
        await SaveAsync(marker + " waiting 5 days", t => t.UnansweredSince = Opened.AddDays(5));

        var items = await ListAsync($"search={marker}");

        Assert.Equal(
            ["waiting 5 days", "waiting 1 day", "answered lately", "answered long ago"],
            items.Select(i => i.GetProperty("subject").GetString()![(marker.Length + 1)..]));
    }

    [Theory]
    [InlineData("status=Resolved", "B")]
    [InlineData("status=New&status=Resolved", "A,B")]
    [InlineData("priority=High", "A")]
    [InlineData("category=Warranty", "B,C")]
    [InlineData("category=Warranty&priority=Low", "C")]
    [InlineData("unassigned=true", "A,C")]
    [InlineData("assigneeId={agent}", "B")]
    [InlineData("assigneeId={agent}&status=New", "")]
    public async Task List_can_be_filtered(string filter, string expected)
    {
        var marker = NewMarker();
        await SaveAsync(marker + " A", t => t.Priority = TicketPriority.High);
        await SaveAsync(marker + " B", t =>
        {
            t.Status = TicketStatus.Resolved;
            t.Category = TicketCategory.Warranty;
            t.AssignedAgentId = _agent.Id;
        });
        await SaveAsync(marker + " C", t =>
        {
            t.Status = TicketStatus.InProgress;
            t.Category = TicketCategory.Warranty;
            t.Priority = TicketPriority.Low;
        });

        var items = await ListAsync($"search={marker}&{filter.Replace("{agent}", _agent.Id.ToString())}");

        Assert.Equal(expected, string.Join(",", items.Select(i => i.GetProperty("subject").GetString()![^1]).Order()));
    }

    [Fact]
    public async Task Search_finds_the_number_part_of_the_name_and_part_of_the_subject()
    {
        var marker = NewMarker();
        var ticket = await SaveAsync($"הליכון {marker} 50%_off", t => t.CustomerName = $"Noa {marker} כהן");

        foreach (var search in new[]
        {
            ticket.Number.ToString(), $"#{ticket.Number}", $" {marker.ToUpperInvariant()} כה", $"noa {marker}",
            $"הליכון {marker}", $"{marker} 50%_",
        })
        {
            var items = await ListAsync($"search={Uri.EscapeDataString(search)}");
            Assert.Contains(items, i => i.GetProperty("id").GetGuid() == ticket.Id);
        }

        // The special characters of the database's search are ordinary text here.
        foreach (var search in new[] { $"{marker}%off", $"{marker}_50", $"{marker}\\" })
            Assert.Empty(await ListAsync($"search={Uri.EscapeDataString(search)}"));
    }

    [Fact]
    public async Task List_is_split_into_pages_without_gaps_or_repeats()
    {
        var marker = NewMarker();
        for (var i = 0; i < 5; i++)
            await SaveAsync($"{marker} {i}");

        var seen = new List<string?>();
        for (var page = 1; page <= 4; page++)
        {
            var response = await _browser.GetFromJsonAsync<JsonElement>($"{Url}?search={marker}&page={page}&pageSize=2");
            Assert.Equal(5, response.GetProperty("total").GetInt32());
            seen.AddRange(response.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("subject").GetString()));
        }

        Assert.Equal(5, seen.Count);
        Assert.Equal(5, seen.Distinct().Count());
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=101", "pageSize")]
    [InlineData("status=Unknown", "status")]
    [InlineData("assigneeId=me", "assigneeId")]
    [InlineData("search=%00", "search")]
    public async Task Invalid_filters_are_refused_and_named(string query, string field) =>
        await AssertInvalidAsync(await _browser.GetAsync($"{Url}?{query}"), field);

    // ---- Details ----

    [Fact]
    public async Task Details_show_contact_details_notes_and_history_with_names()
    {
        var ticket = await SaveAsync("פרטים", t =>
        {
            t.Assign(_agent.Id, _agent.Id, Opened.AddHours(1));
            t.ChangeStatus(TicketStatus.InProgress, _agent.Id, Opened.AddHours(2));
            t.AddInternalNote("הערה פנימית", _agent.Id, Opened.AddHours(3));
            t.AddCustomerReply("תשובת לקוח", Opened.AddHours(4));
        });

        var details = await GetAsync(ticket.Id);

        Assert.Equal("customer@example.com", details.GetProperty("email").GetString());
        Assert.Equal("050-0000000", details.GetProperty("phone").GetString());
        Assert.Equal(_agent.Name, details.GetProperty("assignee").GetProperty("name").GetString());
        Assert.Equal(
            ["WaitingForCustomer", "Resolved"],
            details.GetProperty("nextStatuses").EnumerateArray().Select(s => s.GetString()));

        var messages = details.GetProperty("messages").EnumerateArray().ToList();
        Assert.Equal(["הערה פנימית", "תשובת לקוח"], messages.Select(m => m.GetProperty("body").GetString()));
        Assert.True(messages[0].GetProperty("isInternal").GetBoolean());
        Assert.Equal(_agent.Name, messages[0].GetProperty("author").GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, messages[1].GetProperty("author").ValueKind);

        var history = details.GetProperty("history").EnumerateArray().ToList();
        Assert.Equal(["AssigneeChanged", "StatusChanged"], history.Select(h => h.GetProperty("type").GetString()));
        Assert.Equal(_agent.Name, history[0].GetProperty("newValue").GetString());
        Assert.DoesNotContain("tokenHash", details.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    // ---- Changes ----

    [Fact]
    public async Task Status_priority_and_assignee_change_together_and_are_recorded()
    {
        var ticket = await SaveAsync("שינוי");

        var response = await PatchAsync(ticket.Id, new
        {
            version = ticket.Version, status = "InProgress", priority = "High", assigneeId = _agent.Id,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var details = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("InProgress", details.GetProperty("status").GetString());
        Assert.NotEqual(ticket.Version, details.GetProperty("version").GetUInt32());
        var saved = await LoadAsync(ticket.Id);
        Assert.Equal(TicketPriority.High, saved.Priority);
        Assert.Equal(_agent.Id, saved.AssignedAgentId);
        Assert.Equal(3, saved.Events.Count);
        Assert.All(saved.Events, e => Assert.Equal(_agent.Id, e.ActorId));
    }

    [Fact]
    public async Task Assignee_is_removed_by_null_and_kept_when_left_out()
    {
        var ticket = await SaveAsync("שיוך", t => t.AssignedAgentId = _agent.Id);

        var kept = await PatchAsync(ticket.Id, new { version = ticket.Version, priority = "High" });
        var version = (await kept.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("version").GetUInt32();
        Assert.Equal(_agent.Id, (await LoadAsync(ticket.Id)).AssignedAgentId);

        await PatchAsync(ticket.Id, new { version, assigneeId = (Guid?)null });
        Assert.Null((await LoadAsync(ticket.Id)).AssignedAgentId);
    }

    [Theory]
    [InlineData("Closed")]
    [InlineData("New")]
    public async Task Forbidden_status_change_is_refused_and_nothing_is_saved(string status)
    {
        var ticket = await SaveAsync("אסור");

        var response = await PatchAsync(ticket.Id, new { version = ticket.Version, status, priority = "High" });

        await AssertInvalidAsync(response, "status");
        var saved = await LoadAsync(ticket.Id);
        Assert.Equal(TicketPriority.Normal, saved.Priority);
        Assert.Empty(saved.Events);
    }

    [Fact]
    public async Task Ticket_cannot_be_assigned_to_a_disabled_or_unknown_user()
    {
        var ticket = await SaveAsync("שיוך אסור");
        var disabled = await _api.CreateUserAsync();
        await using (var db = _database.CreateContext())
            await db.Users.Where(u => u.Id == disabled.Id).ExecuteUpdateAsync(u => u.SetProperty(x => x.Active, false));

        foreach (var assigneeId in new[] { disabled.Id, Guid.NewGuid() })
        {
            await AssertInvalidAsync(
                await PatchAsync(ticket.Id, new { version = ticket.Version, assigneeId }), "assigneeId");
        }
    }

    [Fact]
    public async Task Change_without_a_version_is_refused() =>
        await AssertInvalidAsync(await PatchAsync((await SaveAsync("ללא גרסה")).Id, new { priority = "High" }), "version");

    // ---- Replies and notes ----

    [Fact]
    public async Task Reply_and_wait_answers_the_customer_and_records_both_steps()
    {
        var token = AccessToken.Create();
        var ticket = await SaveAsync("תשובה", t => t.TokenHash = AccessToken.Hash(token));

        var response = await PostAsync(ticket.Id, "messages", new
        {
            version = ticket.Version, body = " איזה דגם? ", waitForCustomer = true,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var details = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("WaitingForCustomer", details.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, details.GetProperty("unansweredSince").ValueKind);
        Assert.Equal(
            ["InProgress", "WaitingForCustomer"],
            details.GetProperty("history").EnumerateArray().Select(h => h.GetProperty("newValue").GetString()));

        var customerView = await _api.CreateBrowser().GetFromJsonAsync<JsonElement>($"{PublicUrl}/{token}");
        Assert.Equal("איזה דגם?", customerView.GetProperty("messages")[0].GetProperty("body").GetString());
    }

    [Fact]
    public async Task Internal_note_stays_hidden_from_the_customer_who_keeps_waiting()
    {
        var token = AccessToken.Create();
        var ticket = await SaveAsync("הערה", t => t.TokenHash = AccessToken.Hash(token));

        var response = await PostAsync(ticket.Id, "messages", new
        {
            version = ticket.Version, body = "secret note", isInternal = true,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull((await LoadAsync(ticket.Id)).UnansweredSince);
        Assert.DoesNotContain("secret note", await _api.CreateBrowser().GetStringAsync($"{PublicUrl}/{token}"));
    }

    [Fact]
    public async Task Invalid_messages_are_refused()
    {
        var ticket = await SaveAsync("לא תקין");
        var version = ticket.Version;

        await AssertInvalidAsync(await PostAsync(ticket.Id, "messages", new { version, body = " " }), "body");
        await AssertInvalidAsync(await PostAsync(
            ticket.Id, "messages", new { version, body = "x", isInternal = true, waitForCustomer = true }), "waitForCustomer");
    }

    // ---- Conflicts ----

    [Fact]
    public async Task Agent_cannot_answer_or_change_a_ticket_after_an_unseen_customer_reply()
    {
        var token = AccessToken.Create();
        var ticket = await SaveAsync("התנגשות", t => t.TokenHash = AccessToken.Hash(token));
        var version = ticket.Version;
        await _api.CreateBrowser().PostAsJsonAsync($"{PublicUrl}/{token}/messages", new { body = "עוד פרט חשוב" });

        var refused = new[]
        {
            await PostAsync(ticket.Id, "messages", new { version, body = "תשובה" }),
            await PatchAsync(ticket.Id, new { version, status = "InProgress" }),
            await PostAsync(ticket.Id, "link", new { version }),
        };

        Assert.All(refused, r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        var saved = await LoadAsync(ticket.Id);
        Assert.Single(saved.Messages);
        Assert.Equal(TicketStatus.New, saved.Status);
        Assert.NotNull(saved.UnansweredSince);
    }

    [Fact]
    public async Task Change_saved_by_someone_else_at_the_same_moment_is_not_overwritten()
    {
        var ticket = await SaveAsync("בו זמנית");
        await using var other = _database.CreateContext();
        await using var transaction = await other.Database.BeginTransactionAsync();
        await other.Tickets.Where(t => t.Id == ticket.Id)
            .ExecuteUpdateAsync(t => t.SetProperty(x => x.Priority, TicketPriority.Low));

        // The other change is not committed yet, so this request still loads the old version
        // and passes the first check. Its save then waits for the other change to finish.
        var request = PatchAsync(ticket.Id, new { version = ticket.Version, priority = "High" });
        await WaitUntilASaveIsBlockedAsync();
        await transaction.CommitAsync();

        Assert.Equal(HttpStatusCode.Conflict, (await request).StatusCode);
        var saved = await LoadAsync(ticket.Id);
        Assert.Equal(TicketPriority.Low, saved.Priority);
        Assert.Empty(saved.Events);
    }

    [Fact]
    public async Task Closed_ticket_can_be_read_but_not_changed()
    {
        var ticket = await SaveAsync("סגור", t =>
            (t.Status, t.ClosedAt, t.UnansweredSince) = (TicketStatus.Closed, Opened, null));
        var version = ticket.Version;

        var refused = new[]
        {
            await PostAsync(ticket.Id, "messages", new { version, body = "תשובה" }),
            await PostAsync(ticket.Id, "messages", new { version, body = "הערה", isInternal = true }),
            await PatchAsync(ticket.Id, new { version, status = "InProgress" }),
            await PatchAsync(ticket.Id, new { version, priority = "High" }),
            await PatchAsync(ticket.Id, new { version, assigneeId = _agent.Id }),
            await PostAsync(ticket.Id, "link", new { version }),
        };

        Assert.All(refused, r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        Assert.Equal(version, (await GetAsync(ticket.Id)).GetProperty("version").GetUInt32());
    }

    // ---- Link and delete ----

    [Fact]
    public async Task New_link_replaces_the_old_one_and_is_recorded()
    {
        var oldToken = AccessToken.Create();
        var ticket = await SaveAsync("קישור", t => t.TokenHash = AccessToken.Hash(oldToken));

        var response = await PostAsync(ticket.Id, "link", new { version = ticket.Version });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var newToken = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        var customer = _api.CreateBrowser();
        Assert.Equal(HttpStatusCode.NotFound, (await customer.GetAsync($"{PublicUrl}/{oldToken}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await customer.GetAsync($"{PublicUrl}/{newToken}")).StatusCode);
        var change = Assert.Single((await LoadAsync(ticket.Id)).Events);
        Assert.Equal(TicketEventType.LinkReplaced, change.Type);
        Assert.Null(change.NewValue);
    }

    [Fact]
    public async Task Only_an_admin_can_delete_a_ticket_and_everything_in_it_goes()
    {
        var token = AccessToken.Create();
        var ticket = await SaveAsync("מחיקה", t =>
        {
            t.TokenHash = AccessToken.Hash(token);
            t.AddStaffReply("תשובה", _agent.Id, Opened);
            t.ChangePriority(TicketPriority.High, _agent.Id, Opened);
        });
        var admin = await _api.LogInAsync(await _api.CreateUserAsync(UserRole.Admin));

        Assert.Equal(HttpStatusCode.Forbidden, (await _browser.DeleteAsync($"{Url}/{ticket.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _browser.GetAsync($"{Url}/{ticket.Id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{Url}/{ticket.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"{Url}/{ticket.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _api.CreateBrowser().GetAsync($"{PublicUrl}/{token}")).StatusCode);
        await using var db = _database.CreateContext();
        Assert.False(await db.Messages.AnyAsync(m => m.TicketId == ticket.Id));
        Assert.False(await db.TicketEvents.AnyAsync(e => e.TicketId == ticket.Id));
    }

    // ---- Permissions ----

    [Theory]
    [InlineData("GET", "")]
    [InlineData("GET", "/{id}")]
    [InlineData("PATCH", "/{id}")]
    [InlineData("POST", "/{id}/messages")]
    [InlineData("POST", "/{id}/link")]
    [InlineData("DELETE", "/{id}")]
    public async Task Tickets_need_a_login_with_an_own_password_and_a_csrf_token(string method, string path)
    {
        var ticket = await SaveAsync("הרשאות");
        var newcomer = await _api.LogInAsync(await _api.CreateUserAsync(UserRole.Admin, mustChangePassword: true));
        var admin = await _api.LogInAsync(await _api.CreateUserAsync(UserRole.Admin));
        admin.DefaultRequestHeaders.Remove("X-CSRF-Token");

        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(_api.CreateBrowser()));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(newcomer));
        Assert.Equal(method == "GET" ? HttpStatusCode.OK : HttpStatusCode.BadRequest, await SendAsync(admin));
        Assert.Equal(ticket.Version, (await LoadAsync(ticket.Id)).Version);

        async Task<HttpStatusCode> SendAsync(HttpClient client)
        {
            var request = new HttpRequestMessage(new HttpMethod(method), Url + path.Replace("{id}", ticket.Id.ToString()));
            if (method is "PATCH" or "POST")
                request.Content = JsonContent.Create(new { version = ticket.Version, body = "תשובה", priority = "High" });
            return (await client.SendAsync(request)).StatusCode;
        }
    }

    [Fact]
    public async Task Unknown_ticket_is_not_found()
    {
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await _browser.GetAsync($"{Url}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PatchAsync(id, new { version = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await PostAsync(id, "messages", new { version = 1, body = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(id, "link", new { version = 1 })).StatusCode);
    }

    // ---- Helpers ----

    // Tests share a database, so each list test searches only for its own tickets.
    private static string NewMarker() => $"m{Guid.NewGuid():N}";

    private async Task<Ticket> SaveAsync(string subject, Action<Ticket>? prepare = null)
    {
        var ticket = new Ticket
        {
            TokenHash = AccessToken.Hash(AccessToken.Create()),
            CustomerName = "לקוח בדיקה",
            Email = "customer@example.com",
            Phone = "050-0000000",
            Subject = subject,
            Description = "תיאור",
            CreatedAt = Opened,
            UpdatedAt = Opened,
            UnansweredSince = Opened,
        };
        prepare?.Invoke(ticket);
        await using var db = _database.CreateContext();
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();
        return ticket;
    }

    private async Task<Ticket> LoadAsync(Guid id)
    {
        await using var db = _database.CreateContext();
        return await db.Tickets.Include(t => t.Messages).Include(t => t.Events).SingleAsync(t => t.Id == id);
    }

    private async Task WaitUntilASaveIsBlockedAsync()
    {
        await using var db = _database.CreateContext();
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (await db.Database.SqlQuery<int>(
                $"""SELECT count(*)::int AS "Value" FROM pg_locks WHERE NOT granted""").SingleAsync() > 0)
            {
                return;
            }
            await Task.Delay(50);
        }
        Assert.Fail("No save was blocked.");
    }

    private async Task<List<JsonElement>> ListAsync(string query) =>
        [.. (await _browser.GetFromJsonAsync<JsonElement>($"{Url}?{query}")).GetProperty("items").EnumerateArray()];

    private Task<JsonElement> GetAsync(Guid id) => _browser.GetFromJsonAsync<JsonElement>($"{Url}/{id}");

    private Task<HttpResponseMessage> PatchAsync(Guid id, object body) =>
        _browser.PatchAsJsonAsync($"{Url}/{id}", body);

    private Task<HttpResponseMessage> PostAsync(Guid id, string action, object body) =>
        _browser.PostAsJsonAsync($"{Url}/{id}/{action}", body);

    private static async Task AssertInvalidAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal([field], problem.GetProperty("errors").EnumerateObject().Select(e => e.Name));
    }
}
