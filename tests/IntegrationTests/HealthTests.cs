using System.Net;

namespace ServiceDesk.IntegrationTests;

public class HealthTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Health_is_ok_when_the_database_is_reachable()
    {
        await using var api = new ApiFactory(postgres.ConnectionString);

        var response = await api.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Health_fails_when_the_database_is_unreachable()
    {
        // Nothing listens on port 1, so the connection is refused at once.
        await using var api = new ApiFactory("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x");

        var response = await api.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_address_returns_problem_details()
    {
        await using var api = new ApiFactory(postgres.ConnectionString);

        var response = await api.CreateClient().GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
