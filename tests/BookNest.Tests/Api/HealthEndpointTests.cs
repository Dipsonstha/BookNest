using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BookNest.Tests.Api;

/// <summary>
/// Phase 1's acceptance criteria: the application composes, starts, and reports its own
/// health honestly. These run against the real host through <see cref="WebApplicationFactory{T}"/>,
/// so a broken service registration fails here rather than at deployment.
/// </summary>
public sealed class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly WebApplicationFactory<Program> factory;

    public HealthEndpointTests(WebApplicationFactory<Program> factory)
    {
        this.factory = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
    }

    [Fact]
    public async Task Liveness_reports_healthy_without_touching_the_database()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Readiness_reports_the_state_of_every_dependency()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadAsStringAsync();

        // Healthy or Unhealthy are both acceptable outcomes here - SQL Server may legitimately
        // be unavailable on a given machine. What is asserted is that the check ran and
        // reported on the dependency by name, rather than silently passing.
        using var document = JsonDocument.Parse(body);
        var checks = document.RootElement.GetProperty("checks").EnumerateArray().ToList();

        Assert.Contains(checks, check => check.GetProperty("name").GetString() == "sql-server");
        Assert.All(checks, check => Assert.False(
            string.IsNullOrWhiteSpace(check.GetProperty("status").GetString())));
    }

    [Fact]
    public async Task Database_is_reachable_with_the_configured_connection_string()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);
        var sqlServer = document.RootElement
            .GetProperty("checks")
            .EnumerateArray()
            .Single(check => check.GetProperty("name").GetString() == "sql-server");

        Assert.Equal(
            "Healthy",
            sqlServer.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Unknown_routes_return_a_problem_document_not_an_html_page()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    public void Dispose() => factory.Dispose();
}
