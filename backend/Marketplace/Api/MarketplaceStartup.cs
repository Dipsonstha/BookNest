using System.Text;
using System.Text.Json;
using Marketplace.Data;
using Marketplace.Services;
using Marketplace.Services.Payments;
using Marketplace.Services.Search;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Marketplace.Api;

/// <summary>
/// Everything the marketplace adds to the CMS application, in one place.
/// </summary>
/// <remarks>
/// <para>The marketplace API runs inside the existing CMSEngineV2 host. The whole design
/// problem is adding it without altering how the CMS behaves for its own routes, because the
/// two have incompatible needs: the CMS answers a browser with cookies, Razor views and HTML
/// error pages; the API answers a client with bearer tokens, JSON and problem documents.</para>
///
/// <para>The separation is by path. Everything here is confined to requests beginning
/// <c>/api</c>, and the CMS keeps the pipeline it already had for everything else. Nothing
/// registered here changes a default: the cookie scheme remains the application's default
/// authentication scheme, and API controllers name the bearer scheme explicitly.</para>
/// </remarks>
public static class MarketplaceStartup
{
    /// <summary>Authentication scheme used by <c>/api</c>. The CMS cookie scheme is untouched.</summary>
    public const string BearerScheme = "MarketplaceBearer";

    /// <summary>CORS policy applied to <c>/api</c> only.</summary>
    public const string CorsPolicy = "MarketplaceStorefront";

    /// <summary>The path prefix that separates the marketplace API from every CMS route.</summary>
    public const string ApiPathPrefix = "/api";

    public static bool IsApiRequest(HttpContext context) =>
        context.Request.Path.StartsWithSegments(ApiPathPrefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Registers marketplace services. Call from <c>Program.cs</c> during service configuration.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The JWT signing key is missing or too short. Deliberately fatal: an API that accepts
    /// tokens signed with an absent or guessable key is worse than one that refuses to start.
    /// </exception>
    public static IServiceCollection AddMarketplaceApi(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var options = configuration.GetSection(MarketplaceApiOptions.SectionName)
            .Get<MarketplaceApiOptions>() ?? new MarketplaceApiOptions();

        ValidateSigningKey(options.Jwt);

        services.Configure<MarketplaceApiOptions>(
            configuration.GetSection(MarketplaceApiOptions.SectionName));

        // ---- Data ------------------------------------------------------------------
        var connectionString = configuration.GetConnectionString("DatabaseConnection")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:DatabaseConnection is not configured.");

        services.AddDbContext<MarketplaceDbContext>(db =>
            db.UseSqlServer(connectionString, sql =>
                sql.MigrationsHistoryTable("__MktMigrationsHistory")));

        // ---- Authentication --------------------------------------------------------
        // AddAuthentication() with no argument does not change the default scheme, which the
        // CMS set to cookies. This only adds a second, named scheme alongside it.
        services.AddAuthentication()
            .AddJwtBearer(BearerScheme, jwt =>
            {
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = options.Jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = options.Jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(options.Jwt.SigningKey)),
                    ValidateLifetime = true,

                    // No tolerance for expiry. The default five minutes means a revoked or
                    // expired token keeps working for five minutes longer than it should.
                    ClockSkew = TimeSpan.Zero,
                };

                // The bearer handler's default challenge is a 401 with a WWW-Authenticate
                // header and an empty body. The body is filled in by the API branch's
                // status-code handler so a client always receives problem+json.
                jwt.MapInboundClaims = false;
            });

        // ---- CORS ------------------------------------------------------------------
        services.AddCors(cors => cors.AddPolicy(CorsPolicy, policy =>
        {
            if (options.Cors.AllowedOrigins.Length == 0)
            {
                // No origins configured means same-origin only, which is correct behind a
                // reverse proxy. Never AllowAnyOrigin.
                policy.WithOrigins().AllowCredentials();
                return;
            }

            policy.WithOrigins(options.Cors.AllowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }));

        // ---- Authorization ---------------------------------------------------------
        // Named policies over the bearer scheme. These add to the container; the CMS's own
        // route-based permission checks are untouched and keep governing CMS routes.
        services.AddAuthorization(auth =>
        {
            auth.AddPolicy(MarketplacePolicies.CatalogueAdmin, policy => policy
                .AddAuthenticationSchemes(BearerScheme)
                .RequireAuthenticatedUser()
                .RequireRole(MarketplacePolicies.AdminRoles));

            auth.AddPolicy(MarketplacePolicies.Moderator, policy => policy
                .AddAuthenticationSchemes(BearerScheme)
                .RequireAuthenticatedUser()
                .RequireRole(MarketplacePolicies.ModeratorRoles));
        });

        // ---- Marketplace services --------------------------------------------------
        services.AddScoped<IBookSearchStrategy, SqlBookSearchStrategy>();
        services.AddScoped<IBookCatalogService, BookCatalogService>();
        services.AddScoped<IListingService, ListingService>();
        services.AddScoped<IAddressService, AddressService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IOrderReader>(sp => sp.GetRequiredService<IOrderService>());
        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddScoped<IOrderExpiryService, OrderExpiryService>();

        // The production caller for the expiry sweep. Without it, stock reserved by an
        // abandoned checkout is never returned. Honours Marketplace:Checkout:ExpirySweepEnabled.
        services.AddHostedService<OrderExpiryWorker>();

        // Payment providers. Cash on delivery only for now; a second registration is all an
        // online provider needs, and nothing above IPaymentProvider changes.
        services.AddScoped<IPaymentProvider, CashOnDeliveryProvider>();
        services.AddScoped<IPaymentProviderRegistry, PaymentProviderRegistry>();

        // ---- Errors ----------------------------------------------------------------
        services.AddProblemDetails();
        services.AddExceptionHandler<ApiExceptionHandler>();

        // ---- Controllers -----------------------------------------------------------
        // The API controllers live in this library rather than in the CMS project, so the
        // host has to be told to look here for them.
        services.AddControllers()
            .AddApplicationPart(typeof(MarketplaceStartup).Assembly);

        return services;
    }

    /// <summary>
    /// Installs the <c>/api</c> pipeline branch. Call from <c>Program.cs</c> immediately after
    /// <c>UseRouting</c> and before <c>UseAuthentication</c>.
    /// </summary>
    /// <remarks>
    /// Everything added here runs only for <c>/api</c> requests. CMS routes flow through the
    /// application's existing middleware untouched.
    /// </remarks>
    public static IApplicationBuilder UseMarketplaceApi(this IApplicationBuilder app)
    {
        return app.UseWhen(IsApiRequest, api =>
        {
            // Unhandled exceptions become problem documents rather than a redirect to the
            // CMS's Razor error view.
            api.UseExceptionHandler();

            // Fills in a body for status codes produced without one - notably the 401 from the
            // bearer handler's challenge and the 403 from an authorization failure.
            api.UseStatusCodePages(WriteProblemForEmptyStatusCode);

            api.UseCors(CorsPolicy);

            // Resolves the caller from a bearer token when one is present, without requiring
            // it.
            //
            // ASP.NET Core's authentication middleware only populates HttpContext.User from the
            // *default* scheme, which here is the CMS's cookie scheme and must stay that way.
            // On an endpoint marked [AllowAnonymous] nothing else authenticates, so a perfectly
            // valid marketplace token was being ignored and an owner looking at their own
            // unpublished listing was indistinguishable from a stranger.
            //
            // Endpoints that require authentication are unaffected - [Authorize] names the
            // bearer scheme explicitly and would run it anyway. This exists for the endpoints
            // that are public but behave differently for the owner.
            api.Use(async (context, next) =>
            {
                if (context.User.Identity?.IsAuthenticated != true
                    && context.Request.Headers.ContainsKey("Authorization"))
                {
                    var result = await context.AuthenticateAsync(BearerScheme);

                    if (result.Succeeded)
                    {
                        context.User = result.Principal;
                    }
                }

                await next();
            });
        });
    }

    private static async Task WriteProblemForEmptyStatusCode(StatusCodeContext context)
    {
        var response = context.HttpContext.Response;

        if (response.HasStarted || response.ContentLength.HasValue || response.ContentType is not null)
        {
            return;
        }

        var (title, detail, errorCode) = response.StatusCode switch
        {
            StatusCodes.Status401Unauthorized => (
                "Unauthorized",
                "This endpoint requires authentication. Send a bearer token in the Authorization header.",
                "unauthorized"),
            StatusCodes.Status403Forbidden => (
                "Forbidden",
                "You are authenticated but not permitted to perform this action.",
                "forbidden"),
            StatusCodes.Status404NotFound => (
                "Not found",
                "No endpoint matches this route.",
                "endpoint_not_found"),
            StatusCodes.Status405MethodNotAllowed => (
                "Method not allowed",
                "This endpoint does not accept that HTTP method.",
                "method_not_allowed"),
            _ => (
                "Request failed",
                "The request could not be completed.",
                "request_failed"),
        };

        response.ContentType = "application/problem+json";

        await response.WriteAsync(JsonSerializer.Serialize(new
        {
            type = $"https://tools.ietf.org/html/rfc9110#section-15.5.{response.StatusCode - 399}",
            title,
            status = response.StatusCode,
            detail,
            instance = $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}",
            errorCode,
            traceId = context.HttpContext.TraceIdentifier,
        }));
    }

    private static void ValidateSigningKey(JwtOptions jwt)
    {
        if (string.IsNullOrWhiteSpace(jwt.SigningKey)
            || Encoding.UTF8.GetByteCount(jwt.SigningKey) < JwtOptions.MinimumSigningKeyLength)
        {
            throw new InvalidOperationException(
                $"Marketplace:Jwt:SigningKey is not configured, or is shorter than " +
                $"{JwtOptions.MinimumSigningKeyLength} bytes. The marketplace API signs its access " +
                "tokens with this key; without a strong secret they can be forged. Set it via the " +
                "environment variable Marketplace__Jwt__SigningKey, or in the application's " +
                "appsettings.json, which is not committed.");
        }
    }
}
