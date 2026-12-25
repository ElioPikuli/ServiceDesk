using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ServiceDesk.IntegrationTests;

/// <summary>Serves a small stand-in for the built front end. No database is needed.</summary>
public sealed class WebPagesTests : IDisposable
{
    private readonly DirectoryInfo _webRoot = Directory.CreateTempSubdirectory("servicedesk-web");
    private readonly WebApplicationFactory<Program> _api;
    private readonly HttpClient _client;

    public WebPagesTests()
    {
        File.WriteAllText(Path.Combine(_webRoot.FullName, "index.html"), "the front end");
        _webRoot.CreateSubdirectory("assets");
        File.WriteAllText(Path.Combine(_webRoot.FullName, "assets", "index-abc123.js"), "code");

        _api = new ApiFactory("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x")
            .WithWebHostBuilder(builder => builder.UseWebRoot(_webRoot.FullName));
        _client = _api.CreateClient();
    }

    public void Dispose()
    {
        _api.Dispose();
        _webRoot.Delete(recursive: true);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/t/dev-ticket-1")]
    [InlineData("/staff/tickets/5492bd9e-7531-4e9f-adb6-0502e5104ada")]
    [InlineData("/no/such/page")]
    public async Task Page_addresses_return_the_front_end_without_long_caching(string address)
    {
        var response = await _client.GetAsync(address);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("the front end", await response.Content.ReadAsStringAsync());
        Assert.Equal("no-cache", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task Built_files_are_cached_and_missing_files_are_not_found()
    {
        var file = await _client.GetAsync("/assets/index-abc123.js");
        Assert.Equal("text/javascript", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal(TimeSpan.FromDays(365), file.Headers.CacheControl?.MaxAge);

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/assets/index-old.js")).StatusCode);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Unknown_api_address_is_an_error_and_not_a_page(string method)
    {
        var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), "/api/unknown"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/api/unknown", HttpStatusCode.NotFound)]
    [InlineData("/api/public/tickets/x", HttpStatusCode.InternalServerError)]
    public async Task Every_answer_has_the_security_headers(string address, HttpStatusCode status)
    {
        var response = await _client.GetAsync(address);

        Assert.Equal(status, response.StatusCode);
        Assert.Contains("default-src 'self'", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
    }
}
