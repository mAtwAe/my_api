using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace my_api.Tests;

// Starts the real API in memory (no network, no AWS) and calls its endpoints.
public class ApiEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AmplifyOrigin = "https://master.d3b5to6e3jjp6h.amplifyapp.com";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Root_ReturnsRunningMessage()
    {
        var text = await _client.GetStringAsync("/");

        Assert.Equal("my_api is running", text);
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/health");
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok", body?.Status);
        Assert.Equal("local", body?.Stage);
    }

    [Theory]
    [InlineData("/api/hello", "Hello, Flutter!")]
    [InlineData("/api/hello?name=Ali", "Hello, Ali!")]
    [InlineData("/api/hello?name=%20", "Hello, Flutter!")]
    public async Task Hello_ReturnsGreeting(string url, string expected)
    {
        var body = await _client.GetFromJsonAsync<HelloResponse>(url);

        Assert.Equal(expected, body?.Message);
    }

    [Fact]
    public async Task Cors_AllowsConfiguredFrontend()
    {
        var response = await SendWithOriginAsync(AmplifyOrigin);

        Assert.Equal(AmplifyOrigin, AllowedOrigin(response));
    }

    [Fact]
    public async Task Cors_BlocksUnknownWebsite()
    {
        var response = await SendWithOriginAsync("https://evil.example.com");

        Assert.Null(AllowedOrigin(response));
    }

    [Fact]
    public async Task UnhandledException_ReturnsCleanServerError()
    {
        var client = factory
            .WithWebHostBuilder(b => b.ConfigureServices(s =>
                s.AddSingleton<IStartupFilter, ThrowingRouteStartupFilter>()))
            .CreateClient();

        var response = await client.GetAsync("/test/throw");
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("Internal server error", body?.Error);
    }

    private Task<HttpResponseMessage> SendWithOriginAsync(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/hello");
        request.Headers.Add("Origin", origin);
        return _client.SendAsync(request);
    }

    private static string? AllowedOrigin(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values)
            ? values.Single()
            : null;

    private sealed record HealthResponse(string Status, string Stage, string Environment, DateTime TimeUtc);
    private sealed record HelloResponse(string Message);
    private sealed record ErrorResponse(string Error);

    // Test-only: adds a route that throws, to check the error-handling middleware.
    private sealed class ThrowingRouteStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Map("/test/throw", b => b.Run(_ => throw new InvalidOperationException("test failure")));
        };
    }
}
