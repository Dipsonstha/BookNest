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

    /// <summary>
    /// Whether this instance runs the background order-expiry sweep.
    /// </summary>
    /// <remarks>
    /// <para>On by default: without the sweep, an abandoned checkout holds its reserved stock
    /// forever, so a single-copy listing disappears from browse permanently.</para>
    /// <para>Turn it off when running the marketplace test suite. Those tests create orders,
    /// backdate them and then drive <c>IOrderExpiryService</c> themselves; a sweep running in
    /// the background would expire the fixtures first and the assertions would race. See the
    /// testing section of the README.</para>
    /// </remarks>
    public bool ExpirySweepEnabled { get; init; } = true;

    /// <summary>
    /// Seconds between sweeps.
    /// </summary>
    /// <remarks>
    /// The cost of a longer interval is that stock comes back later than the window promises;
    /// the cost of a shorter one is a query per instance per interval against an indexed
    /// predicate. A minute is comfortably on the cheap side of both.
    /// </remarks>
    public int ExpirySweepIntervalSeconds { get; init; } = 60;

    /// <summary>
    /// Maximum orders expired in a single sweep.
    /// </summary>
    /// <remarks>
    /// Bounds the work and the memory of one pass. A backlog larger than this drains over
    /// several intervals instead of one long transaction-heavy sweep.
    /// </remarks>
    public int ExpirySweepBatchSize { get; init; } = 200;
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
    /// <para>Never a wildcard. The marketplace API authenticates with a bearer token in the
    /// <c>Authorization</c> header, not with a cookie, so what matters for a browser client is
    /// that the policy permits that header - <c>AllowAnyHeader</c> does.</para>
    ///
    /// <para>The policy also sets <c>AllowCredentials</c>. That is not what carries marketplace
    /// authentication, and it is left in place deliberately: browsers refuse to combine
    /// credentials with a wildcard origin, so the pairing makes a wildcard impossible to
    /// introduce here by accident. Against an explicit origin list it grants nothing extra - a
    /// CMS cookie sent to <c>/api</c> authenticates nothing, because every endpoint that
    /// requires authentication names the bearer scheme.</para>
    ///
    /// <para>An empty list means same-origin only, which is correct behind a reverse proxy.</para>
    /// </remarks>
    public string[] AllowedOrigins { get; init; } = [];
}
