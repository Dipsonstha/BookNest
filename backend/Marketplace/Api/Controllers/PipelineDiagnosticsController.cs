using System.Security.Claims;
using Marketplace.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

namespace Marketplace.Api.Controllers;

/// <summary>
/// Endpoints that exist to prove the <c>/api</c> pipeline behaves correctly, before any
/// marketplace functionality is built on it.
/// </summary>
/// <remarks>
/// <para>Every action is <b>Development only</b> and returns 404 in any other environment. They
/// deliberately provoke 401, 403 and 500 responses, which is exactly what should not be
/// reachable in production.</para>
/// <para>They are here rather than only in the test project because the pipeline they exercise
/// is the real one - authentication schemes, status-code handling and problem-document writing
/// all behave differently under a test double.</para>
/// </remarks>
[ApiController]
[Route("api/diagnostics")]
public sealed class PipelineDiagnosticsController : ControllerBase
{
    private readonly IWebHostEnvironment environment;

    public PipelineDiagnosticsController(IWebHostEnvironment environment)
    {
        this.environment = environment;
    }

    private bool Available => environment.IsDevelopment();

    /// <summary>Anonymous. Proves an unauthenticated caller can reach the API at all.</summary>
    [HttpGet("anonymous")]
    [AllowAnonymous]
    public IActionResult Anonymous() =>
        Available ? Ok(new { reached = true, authenticated = User.Identity?.IsAuthenticated ?? false }) : NotFound();

    /// <summary>
    /// Requires a valid bearer token. Without one this must return 401 with problem+json -
    /// never a 302 to the CMS login page.
    /// </summary>
    [HttpGet("authenticated")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    public IActionResult Authenticated() =>
        Available
            ? Ok(new
            {
                userId = User.FindFirst("sub")?.Value,
                name = User.FindFirst("name")?.Value,
                roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray(),
            })
            : NotFound();

    /// <summary>
    /// Requires a bearer token carrying the Administrator role. A valid token without it must
    /// return 403, not 401.
    /// </summary>
    [HttpGet("administrator")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme, Roles = "Administrator")]
    public IActionResult AdministratorOnly() =>
        Available ? Ok(new { reached = true }) : NotFound();

    /// <summary>A domain refusal. Must surface as 404 problem+json carrying its error code.</summary>
    [HttpGet("not-found")]
    [AllowAnonymous]
    public IActionResult DomainNotFound() =>
        Available ? throw new NotFoundException("Listing", 12345) : NotFound();

    /// <summary>A business-rule refusal. Must surface as 422 problem+json.</summary>
    [HttpGet("rule-violation")]
    [AllowAnonymous]
    public IActionResult DomainRuleViolation() =>
        Available
            ? throw new BusinessRuleException("This listing cannot be purchased.", "listing_not_purchasable")
            : NotFound();

    /// <summary>
    /// An unexpected fault. Must surface as 500 problem+json with a trace id and <b>no</b>
    /// internal detail - no exception message, no stack trace.
    /// </summary>
    [HttpGet("unhandled")]
    [AllowAnonymous]
    public IActionResult Unhandled() =>
        Available
            ? throw new InvalidOperationException("SENSITIVE-INTERNAL-DETAIL-SHOULD-NOT-BE-RETURNED")
            : NotFound();
}
