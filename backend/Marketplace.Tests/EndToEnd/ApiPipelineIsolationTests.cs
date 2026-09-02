using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Marketplace.Tests.EndToEnd;

/// <summary>
/// Proves the two pipelines are separated: <c>/api</c> behaves like an API, and every existing
/// CMS route behaves exactly as it did before the marketplace was added.
/// </summary>
[Collection("api pipeline")]
public class ApiPipelineIsolationTests
{
    private readonly ApiPipelineFixture site;

    public ApiPipelineIsolationTests(ApiPipelineFixture site)
    {
        this.site = site;
        site.RequireSite();
    }

    // ---- the CMS must be unchanged -----------------------------------------------

    [Theory]
    [InlineData("/")]
    [InlineData("/account/login")]
    public async Task Cms_pages_still_render_html(string path)
    {
        var response = await site.Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task An_unknown_cms_route_still_renders_the_html_not_found_page()
    {
        var response = await site.Client.GetAsync("/no-such-cms-page");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task An_unauthenticated_cms_admin_route_still_redirects_to_the_login_page()
    {
        // This is the behaviour that must NOT leak into the API: the cookie scheme answers
        // with a redirect, which is right for a browser and useless to an API client.
        var response = await site.NoRedirect.GetAsync("/admin/dashboard");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location?.ToString() ?? string.Empty);
    }

    [Fact]
    public async Task Cms_routes_carry_no_cors_headers()
    {
        var request = site.Get("/account/login");
        request.Headers.Add("Origin", "http://localhost:3000");

        var response = await site.Client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    // ---- the API answers as an API -------------------------------------------------

    [Fact]
    public async Task The_api_health_endpoint_returns_json()
    {
        var response = await site.Client.GetAsync("api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task An_unknown_api_route_returns_a_problem_document_not_html()
    {
        var response = await site.Client.GetAsync("api/no-such-endpoint");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // ---- authentication ------------------------------------------------------------

    [Fact]
    public async Task An_unauthenticated_api_call_returns_401_and_never_a_redirect()
    {
        var response = await site.NoRedirect.GetAsync("api/diagnostics/authenticated");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task A_valid_token_is_accepted()
    {
        var response = await site.Client.SendAsync(site.Get("api/diagnostics/authenticated", site.Token()));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_token_without_the_required_role_returns_403_not_401()
    {
        // The distinction matters: 401 tells a client to authenticate, 403 tells it not to
        // bother. Getting this wrong sends clients into a pointless sign-in loop.
        var response = await site.Client.SendAsync(
            site.Get("api/diagnostics/administrator", site.Token(role: "User")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task A_token_with_the_required_role_is_accepted()
    {
        var response = await site.Client.SendAsync(
            site.Get("api/diagnostics/administrator", site.Token(role: "Administrator")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_expired_token_is_rejected()
    {
        var response = await site.Client.SendAsync(
            site.Get("api/diagnostics/authenticated", site.Token(lifetimeMinutes: -5)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_token_signed_with_the_wrong_key_is_rejected()
    {
        // Even though it claims the Administrator role.
        var response = await site.Client.SendAsync(
            site.Get("api/diagnostics/administrator", site.ForgedToken()));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_token_for_a_different_audience_is_rejected()
    {
        var response = await site.Client.SendAsync(
            site.Get("api/diagnostics/authenticated", site.Token(overrideAudience: "some-other-app")));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---- error shape ---------------------------------------------------------------

    [Theory]
    [InlineData("api/diagnostics/not-found", HttpStatusCode.NotFound, "not_found")]
    [InlineData("api/diagnostics/rule-violation", HttpStatusCode.UnprocessableEntity, "listing_not_purchasable")]
    [InlineData("api/diagnostics/unhandled", HttpStatusCode.InternalServerError, "internal_error")]
    public async Task Domain_failures_map_to_status_codes_and_carry_an_error_code(
        string path, HttpStatusCode expected, string errorCode)
    {
        var response = await site.Client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(body);
        Assert.Equal(errorCode, document.RootElement.GetProperty("errorCode").GetString());
        Assert.False(string.IsNullOrWhiteSpace(document.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task An_unexpected_fault_leaks_no_internal_detail()
    {
        var response = await site.Client.GetAsync("api/diagnostics/unhandled");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        // The endpoint throws with this exact message. It must reach the log, never the client.
        Assert.DoesNotContain("SENSITIVE-INTERNAL-DETAIL", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("   at ", body);
    }

    // ---- CORS ------------------------------------------------------------------------

    [Fact]
    public async Task A_configured_origin_is_allowed_with_credentials()
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "api/health");
        request.Headers.Add("Origin", "http://localhost:3000");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await site.Client.SendAsync(request);

        Assert.True(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.Equal("http://localhost:3000", string.Join("", response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.True(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task An_unconfigured_origin_gets_no_allow_origin_header()
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "api/health");
        request.Headers.Add("Origin", "https://evil.example");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await site.Client.SendAsync(request);

        // Without the header the browser blocks the response, which is the whole mechanism.
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
