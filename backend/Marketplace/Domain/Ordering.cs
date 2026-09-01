namespace Marketplace.Domain;

/// <summary>One buyer's open cart. Persistent, and there is at most one per user.</summary>
public class Cart
{
    public long CartId { get; set; }

    /// <summary><c>AppUser.UserID</c>. Unique — a user has one cart.</summary>
    public Guid UserId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}

/// <summary>A listing a buyer intends to purchase, with a quantity.</summary>
public class CartItem
{
    public long CartItemId { get; set; }

    public long CartId { get; set; }
    public Cart Cart { get; set; } = null!;

    public long ListingId { get; set; }
    public Listing Listing { get; set; } = null!;

    public int Quantity { get; set; }

    /// <summary>
    /// The price when the item was added — shown to the buyer as "the price has changed since
    /// you added this".
    /// </summary>
    /// <remarks>
    /// <b>This value is never used in any total.</b> Order amounts are always recalculated
    /// from the listing at checkout. It exists to inform the buyer, not to price the order.
    /// </remarks>
    public decimal PriceWhenAdded { get; set; }

    public DateTime AddedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// A delivery address saved by a user. Orders copy the address rather than referencing it, so
/// editing or deleting one never rewrites the history of a completed order.
/// </summary>
public class Address
{
    public long AddressId { get; set; }

    /// <summary><c>AppUser.UserID</c>.</summary>
    public Guid UserId { get; set; }

    public string RecipientName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string? District { get; set; }
    public string? PostalCode { get; set; }

    public bool IsDefault { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

/// <summary>
/// One buyer's order from one seller.
/// </summary>
/// <remarks>
/// <para><b>Why an order has exactly one seller.</b> A cart may hold listings from several
/// sellers; checkout then produces one order per seller, all sharing a
/// <see cref="CheckoutId"/>. Fulfilment, dispatch, cancellation and rejection are each a
/// single seller's decision, so a status spanning several sellers could not answer "is this
/// order shipped?". Splitting keeps the lifecycle honest without a third table.</para>
/// </remarks>
public class Order
{
    public long OrderId { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Human-facing reference, e.g. <c>BN-2609-0001</c>. Unique.</summary>
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>Groups the orders created by one checkout. Shared with the payment that covers
    /// them, which is what lets a single Khalti transaction settle several sellers' orders.</summary>
    public Guid CheckoutId { get; set; }

    /// <summary><c>AppUser.UserID</c> of the buyer.</summary>
    public Guid BuyerUserId { get; set; }

    /// <summary><c>AppUser.UserID</c> of the seller. Every item belongs to this seller.</summary>
    public Guid SellerUserId { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    // Delivery address, copied at checkout rather than referenced. See Address.
    public string ShipToName { get; set; } = string.Empty;
    public string ShipToPhone { get; set; } = string.Empty;
    public string ShipToAddressLine1 { get; set; } = string.Empty;
    public string? ShipToAddressLine2 { get; set; }
    public string ShipToCity { get; set; } = string.Empty;
    public string? ShipToDistrict { get; set; }
    public string? ShipToPostalCode { get; set; }

    /// <summary>Sum of the line totals, computed on the server from listing prices.</summary>
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public string? BuyerNotes { get; set; }

    /// <summary>Set when the order leaves Pending for a terminal or cancelled state.</summary>
    public string? CancellationReason { get; set; }

    public DateTime PlacedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<OrderEvent> Events { get; set; } = new List<OrderEvent>();
}

/// <summary>
/// One line of an order. Book details are copied here so an order still reads correctly years
/// later, after the listing has been archived or the book's metadata corrected.
/// </summary>
public class OrderItem
{
    public long OrderItemId { get; set; }

    public long OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public long ListingId { get; set; }
    public Listing Listing { get; set; } = null!;

    public long BookId { get; set; }

    // Snapshots taken at checkout.
    public string BookTitle { get; set; } = string.Empty;
    public string? BookAuthors { get; set; }
    public BookCondition Condition { get; set; }

    /// <summary>Read from the listing at checkout on the server. Never accepted from a client.</summary>
    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    /// <summary><see cref="UnitPrice"/> × <see cref="Quantity"/>.</summary>
    public decimal LineTotal { get; set; }
}

/// <summary>
/// One order status transition. Append-only, so the full progression and who caused it stays
/// available for support and dispute handling.
/// </summary>
public class OrderEvent
{
    public long OrderEventId { get; set; }

    public long OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public OrderStatus FromStatus { get; set; }
    public OrderStatus ToStatus { get; set; }

    /// <summary><c>AppUser.UserID</c>, or null when the system made the change.</summary>
    public Guid? ActorUserId { get; set; }

    /// <summary>Which side acted: Buyer, Seller, Moderator, System.</summary>
    public string Actor { get; set; } = string.Empty;

    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// A payment covering every order created by one checkout.
/// </summary>
/// <remarks>
/// <para>Kept separate from <see cref="Order"/> so a retry, a partial failure or a refund adds
/// information rather than overwriting the order.</para>
/// <para><b>No commission and no payout in V1.</b> The money captured per line and per order is
/// enough to compute a commission later; adding one then is a matter of new columns and a
/// service, not a restructuring.</para>
/// </remarks>
public class Payment
{
    public long PaymentId { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Ties this payment to the orders from the same checkout.</summary>
    public Guid CheckoutId { get; set; }

    public Guid BuyerUserId { get; set; }

    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    /// <summary>Provider key, e.g. <c>cod</c>, <c>khalti</c>. Resolves the
    /// <c>IPaymentProvider</c> implementation.</summary>
    public string Provider { get; set; } = string.Empty;

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "NPR";

    /// <summary>The provider's own transaction identifier, once it issues one.</summary>
    public string? ProviderReference { get; set; }

    /// <summary>Supplied by the client to make retried checkout requests safe. Unique.</summary>
    public string IdempotencyKey { get; set; } = string.Empty;

    /// <summary>Provider response, retained for reconciliation. Must never contain secrets.</summary>
    public string? ProviderPayload { get; set; }

    public string? FailureReason { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? InitiatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

/// <summary>
/// A refresh token for the API's JWT session, stored hashed.
/// </summary>
/// <remarks>
/// The CMS already has <c>AppUserTokenList</c> with almost the right columns and no rows, but
/// it holds tokens in clear text and has nowhere to record revocation. Using it would mean
/// altering a CMS table, which the approved rules forbid, so the marketplace keeps its own.
/// </remarks>
public class RefreshToken
{
    public long RefreshTokenId { get; set; }

    /// <summary><c>AppUser.UserID</c>.</summary>
    public Guid UserId { get; set; }

    /// <summary>SHA-256 of the token. The token itself is never stored, so a database leak
    /// does not hand over live sessions.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    /// <summary>Set when this token is rotated, pointing at its replacement. A reused token
    /// whose successor already exists indicates theft and revokes the whole chain.</summary>
    public long? ReplacedByTokenId { get; set; }

    public string? CreatedByIp { get; set; }
    public string? UserAgent { get; set; }

    public bool IsActive => RevokedAt is null && DateTime.UtcNow < ExpiresAt;
}
