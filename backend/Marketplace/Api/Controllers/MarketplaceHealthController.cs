using Marketplace.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Controllers;

/// <summary>
/// The marketplace API's own liveness and readiness endpoints.
/// </summary>
/// <remarks>
/// Derives from <see cref="ControllerBase"/>, not from the CMS's <c>BaseController</c>. That
/// base class runs a route-permission check, loads menus, company details and captcha settings,
/// and signs out anonymous callers on every action - all correct for an admin screen and all
/// wrong for an API.
/// </remarks>
[ApiController]
[Route("api")]
[AllowAnonymous]
public sealed class MarketplaceHealthController : ControllerBase
{
    private readonly MarketplaceDbContext db;

    public MarketplaceHealthController(MarketplaceDbContext db)
    {
        this.db = db;
    }

    /// <summary>Is the API reachable and serving JSON. Does not touch the database.</summary>
    [HttpGet("health")]
    public IActionResult Health() => Ok(new
    {
        status = "healthy",
        component = "marketplace-api",
        utc = DateTime.UtcNow,
    });

    /// <summary>Can the API reach its own schema.</summary>
    [HttpGet("health/ready")]
    public async Task<IActionResult> Ready(CancellationToken cancellationToken)
    {
        var canConnect = await db.Database.CanConnectAsync(cancellationToken);

        if (!canConnect)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                status = "unhealthy",
                component = "marketplace-api",
                detail = "The marketplace database is not reachable.",
            });
        }

        var pending = await db.Database.GetPendingMigrationsAsync(cancellationToken);

        return Ok(new
        {
            status = "ready",
            component = "marketplace-api",
            pendingMigrations = pending.ToArray(),
        });
    }
}
