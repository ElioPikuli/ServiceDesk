using System.Net;
using System.Net.Http.Json;

namespace ServiceDesk.IntegrationTests;

public sealed class RateLimitTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>, IDisposable
{
    private const string Url = "/api/public/tickets";
    private readonly ApiFactory _api = new(database.ConnectionString);

    public void Dispose() => _api.Dispose();

    // Refused requests count too, so these need no valid ticket.
    [Theory]
    [InlineData("open", 10)]
    [InlineData("view", 60)]
    [InlineData("reply", 10)]
    [InlineData("login", 10)]
    public async Task Requests_over_the_limit_are_refused_for_that_address_only(string action, int limit)
    {
        var client = _api.CreateClientFrom("203.0.113.1");
        for (var i = 0; i < limit; i++)
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await SendAsync(client, action)).StatusCode);

        var refused = await SendAsync(client, action);

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);
        Assert.True(refused.Headers.RetryAfter?.Delta > TimeSpan.Zero);
        var other = await SendAsync(_api.CreateClientFrom("203.0.113.2"), action);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, other.StatusCode);
    }

    [Fact]
    public async Task Each_action_has_its_own_limit_and_health_has_none()
    {
        var client = _api.CreateClientFrom("203.0.113.1");
        for (var i = 0; i < 11; i++)
            await SendAsync(client, "open");

        Assert.Equal(HttpStatusCode.TooManyRequests, (await SendAsync(client, "open")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(client, "view")).StatusCode);
        for (var i = 0; i < 70; i++)
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string action) => action switch
    {
        "open" => client.PostAsJsonAsync(Url, new { }),
        "view" => client.GetAsync($"{Url}/unknown"),
        "login" => client.PostAsJsonAsync("/api/auth/login", new { }),
        _ => client.PostAsJsonAsync($"{Url}/unknown/messages", new { body = "שלום" }),
    };
}
