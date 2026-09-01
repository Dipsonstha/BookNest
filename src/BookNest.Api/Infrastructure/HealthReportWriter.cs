using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BookNest.Api.Infrastructure;

/// <summary>
/// Renders a health report as JSON. The default writer returns the status word alone, which
/// is not enough to tell a database outage from a slow dependency during an incident.
/// </summary>
internal static class HealthReportWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = false };

    public static Task WriteJsonResponse(
        HttpContext httpContext,
        HealthReport report)
    {
        httpContext.Response.ContentType = "application/json; charset=utf-8";

        var payload = new
        {
            status = report.Status.ToString(),
            totalDurationMs = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                durationMs = entry.Value.Duration.TotalMilliseconds,
                // The exception message can name a server or a database; it is useful to an
                // operator and harmless on an endpoint that is not publicly routed. Keep
                // /health off the public reverse-proxy surface.
                error = entry.Value.Status == HealthStatus.Healthy ? null : entry.Value.Exception?.Message,
            }),
        };

        return httpContext.Response.WriteAsync(JsonSerializer.Serialize(payload, SerializerOptions));
    }
}
