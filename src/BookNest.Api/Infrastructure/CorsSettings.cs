namespace BookNest.Api.Infrastructure;

/// <summary>
/// Origins permitted to call the API with credentials.
///
/// The legacy PHP backend sent <c>Access-Control-Allow-Origin: *</c> from every endpoint
/// (audit E-01), which is what let any page on the internet drive it from a visitor's
/// browser. Wildcards are impossible here by construction: the list is explicit, and
/// because the policy allows credentials the browser rejects a wildcard anyway.
/// </summary>
public sealed class CorsSettings
{
    public const string SectionName = "Cors";
    public const string PolicyName = "BookNestStorefront";

    /// <summary>
    /// Exact scheme + host + port of each allowed caller. Empty in deployed environments,
    /// where the storefront is same-origin behind the reverse proxy and CORS never applies.
    /// </summary>
    public string[] AllowedOrigins { get; init; } = [];
}
