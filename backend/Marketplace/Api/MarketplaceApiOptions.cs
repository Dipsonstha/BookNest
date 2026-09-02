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

    public CheckoutOptions Checkout { get; init; } = new();
}

/// <summary>Checkout, delivery and order-expiry settings.</summary>
public sealed class CheckoutOptions
{
    /// <summary>
    /// Flat delivery fee charged <b>per seller order</b>, not per book.
    /// </summary>
    /// <remarks>
    /// A checkout spanning three sellers produces three orders and three delivery fees, because
    /// three separate parcels are shipped. Zero is a valid value and means free delivery.
    /// District pricing and free-delivery thresholds are deliberately not implemented.
    /// </remarks>
    public decimal DeliveryFeePerOrder { get; init; } = 100m;

    /// <summary>
    /// How long an unpaid online order holds its stock before being expired.
    /// </summary>
    /// <remarks>
    /// Short by design. Between order creation and payment the stock is already decremented, so
    /// a single-copy listing disappears from browse for this long when someone abandons the
    /// provider's page.
    /// </remarks>
    public int OnlineUnpaidExpiryMinutes { get; init; } = 15;

    /// <summary>
    /// How long a cash-on-delivery order waits for the seller to accept it.
    /// </summary>
    /// <remarks>
    /// Days rather than minutes, and the reason the two windows must be separate: a cash order
    /// sitting unaccepted is a seller who has not looked at their dashboard, not an abandoned
    /// checkout. Treating it like one would cancel legitimate orders within the hour.
    /// </remarks>
    public int CashPendingExpiryDays { get; init; } = 7;

    /// <summary>Maximum distinct listings in a single checkout.</summary>
    public int MaxItemsPerCheckout { get; init; } = 50;

    /// <summary>Maximum copies of one listing in a single checkout.</summary>
    public int MaxQuantityPerItem { get; init; } = 20;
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
