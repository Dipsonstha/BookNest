using System;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Marketplace.Tests.EndToEnd;

/// <summary>
/// Drives the running application over HTTP.
/// </summary>
/// <remarks>
/// <para>The <c>/api</c> pipeline cannot be verified any other way. Authentication schemes,
/// status-code handling and problem-document writing all behave differently under a test
/// double than they do in the real host, and the whole point of these tests is that the real
/// host separates two pipelines correctly.</para>
///
/// <para>Requires the site to be running:
/// <c>dotnet run --project backend/CMSEngineV2 --launch-profile http</c>.
/// Override the address with <c>BOOKNEST_TEST_BASEURL</c>. Following the convention of the CMS
/// suite, these fail loudly rather than skipping when the app is not up, so a green run always
/// means they really executed.</para>
///
/// <para>Tokens are minted here with the application's own signing key rather than obtained
/// from a login endpoint, because authentication endpoints are step 6. This tests the pipeline,
/// not the sign-in flow.</para>
/// </remarks>
public sealed class ApiPipelineFixture : IDisposable
{
    public const string DefaultBaseUrl = "http://localhost:5183";

    public string BaseUrl { get; }
    public HttpClient Client { get; }
    public HttpClient NoRedirect { get; }
    public bool IsUp { get; }
    public string? StartupError { get; }

    private readonly string signingKey;
    private readonly string issuer;
    private readonly string audience;
    private readonly string connectionString;
    private int? seededCategoryId;
    private int? seededChildCategoryId;

    public ApiPipelineFixture()
    {
        BaseUrl = (Environment.GetEnvironmentVariable("BOOKNEST_TEST_BASEURL") ?? DefaultBaseUrl).TrimEnd('/');

        var settings = FindAppSettings();
        using (var document = JsonDocument.Parse(File.ReadAllText(settings)))
        {
            var jwt = document.RootElement.GetProperty("Marketplace").GetProperty("Jwt");
            signingKey = jwt.GetProperty("SigningKey").GetString()!;
            issuer = jwt.GetProperty("Issuer").GetString()!;
            audience = jwt.GetProperty("Audience").GetString()!;

            connectionString = document.RootElement
                .GetProperty("ConnectionStrings")
                .GetProperty("DatabaseConnection")
                .GetString()!;
        }

        Client = new HttpClient { BaseAddress = new Uri(BaseUrl + "/"), Timeout = TimeSpan.FromSeconds(60) };
        NoRedirect = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = new Uri(BaseUrl + "/"),
            Timeout = TimeSpan.FromSeconds(60),
        };

        try
        {
            var probe = Client.GetAsync("api/health").GetAwaiter().GetResult();
            IsUp = probe.IsSuccessStatusCode;
            if (!IsUp)
            {
                StartupError = $"GET {BaseUrl}/api/health returned {(int)probe.StatusCode}";
            }
        }
        catch (Exception ex)
        {
            IsUp = false;
            StartupError = ex.Message;
        }
    }

    public void RequireSite()
    {
        Assert.True(
            IsUp,
            $"The application is not running at {BaseUrl}. Start it with " +
            $"'dotnet run --project backend/CMSEngineV2 --launch-profile http'. {StartupError}");
    }

    /// <summary>Mints a valid access token carrying the given roles.</summary>
    /// <summary>
    /// Mints an access token. Each call is a different user unless <paramref name="userId"/>
    /// is supplied - ownership tests need two tokens for the same person, and two for different
    /// people, and getting that wrong would make the tests pass for the wrong reason.
    /// </summary>
    public string Token(
        string? role = null,
        int lifetimeMinutes = 15,
        string? overrideAudience = null,
        Guid? userId = null)
    {
        var claims = new List<Claim>
        {
            new("sub", (userId ?? Guid.NewGuid()).ToString()),
            new("name", "Pipeline Test User"),
        };

        if (role is not null)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);

        // notBefore has to satisfy two things at once: it must already have passed, or the
        // token is not yet valid and the API rejects it (ClockSkew is zero, deliberately); and
        // it must precede expires, or the handler refuses to construct the token at all - which
        // is the case when minting a deliberately expired one.
        var expires = DateTime.UtcNow.AddMinutes(lifetimeMinutes);
        var notBefore = expires.AddMinutes(-1) < DateTime.UtcNow.AddMinutes(-1)
            ? expires.AddMinutes(-1)
            : DateTime.UtcNow.AddMinutes(-1);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: overrideAudience ?? audience,
            claims: claims,
            notBefore: notBefore,
            expires: expires,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>A token signed with the wrong key. Must never authenticate.</summary>
    public string ForgedToken()
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(new string('x', 64))),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: new[] { new Claim("sub", Guid.NewGuid().ToString()), new Claim(ClaimTypes.Role, "Administrator") },
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// A real category id from the seeded tree.
    /// </summary>
    /// <remarks>
    /// Discovered rather than hardcoded. Identity values depend on how many times the seed has
    /// run, so assuming id 1 exists makes the suite pass on one machine and fail on the next.
    /// There is no categories endpoint yet - that arrives with listings - so this reads the
    /// database directly, as the CMS suite's own fixture does.
    /// </remarks>
    public int CategoryId => seededCategoryId ??= QueryInt(
        "SELECT TOP 1 CategoryId FROM MktCategory WHERE ParentCategoryId IS NULL ORDER BY DisplayOrder, CategoryId");

    /// <summary>A category that has a parent, for testing subcategory behaviour.</summary>
    public int ChildCategoryId => seededChildCategoryId ??= QueryInt(
        "SELECT TOP 1 CategoryId FROM MktCategory WHERE ParentCategoryId IS NOT NULL ORDER BY CategoryId");

    private int QueryInt(string sql)
    {
        using var connection = new Microsoft.Data.SqlClient.SqlConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        var value = command.ExecuteScalar();

        Assert.True(
            value is not null and not DBNull,
            "No categories found. Run backend/Marketplace/Migrations/sql/seed-categories.sql.");

        return Convert.ToInt32(value);
    }

    public HttpRequestMessage Get(string path, string? bearer = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (bearer is not null)
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearer);
        }
        return request;
    }

    private static string FindAppSettings()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "CMSEngineV2", "appsettings.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            "Could not locate CMSEngineV2/appsettings.json above " + AppContext.BaseDirectory);
    }

    public void Dispose()
    {
        Client.Dispose();
        NoRedirect.Dispose();
    }
}

[CollectionDefinition("api pipeline")]
public sealed class ApiPipelineCollection : ICollectionFixture<ApiPipelineFixture>
{
}
