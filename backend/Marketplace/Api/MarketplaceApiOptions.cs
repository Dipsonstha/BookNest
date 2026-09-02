namespace Marketplace.Api;

/// <summary>
/// Configuration for the marketplace API, bound from the <c>Marketplace</c> section.
/// </summary>
/// <remarks>
/// Nothing here has a usable default. A missing signing key is a start-up failure rather than
/// a silently insecure default, because an API that accepts tokens signed with a guessable key
/// is worse than one that will not start.
/// </remarks>
public sealed class MarketplaceApiOptions
{
    public const string SectionName = "Marketplace";

    public JwtOptions Jwt { get; init; } = new();

    public CorsOptions Cors { get; init; } = new();
}

public sealed class JwtOptions
{
    /// <summary>
    /// Symmetric signing key, at least 32 bytes. Supplied through configuration - an
    /// environment variable (<c>Marketplace__Jwt__SigningKey</c>) in deployed environments, or
    /// the uncommitted appsettings.json locally. Never in source.
    /// </summary>
    public string SigningKey { get; init; } = string.Empty;

    public string Issuer { get; init; } = "booknest";

    public string Audience { get; init; } = "booknest-storefront";

    /// <summary>Access-token lifetime. Deliberately short; the refresh token carries the session.</summary>
    public int AccessTokenMinutes { get; init; } = 15;

    public int RefreshTokenDays { get; init; } = 14;

    internal const int MinimumSigningKeyLength = 32;
}

public sealed class CorsOptions
{
    /// <summary>
    /// Exact scheme, host and port of each browser origin allowed to call the API.
    /// </summary>
    /// <remarks>
    /// Never a wildcard. The policy allows credentials because authentication is cookie-borne,
    /// and browsers reject a wildcard origin on a credentialed request anyway - so a wildcard
    /// here would not merely be unsafe, it would not work.
    /// </remarks>
    public string[] AllowedOrigins { get; init; } = [];
}
