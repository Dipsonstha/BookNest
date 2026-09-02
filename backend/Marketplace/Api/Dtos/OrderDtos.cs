using System.ComponentModel.DataAnnotations;
using Marketplace.Domain;

namespace Marketplace.Api.Dtos;

// ---- checkout ----------------------------------------------------------------------

/// <summary>One line of a checkout: how many copies of one seller's offer.</summary>
public sealed record CheckoutItemRequest
{
    [Required]
    public Guid ListingId { get; init; }

    [Range(1, 20, ErrorMessage = "Quantity must be between 1 and 20.")]
    public int Quantity { get; init; }
}

/// <summary>
/// A request to buy.
/// </summary>
/// <remarks>
/// <para>Everything financial is absent by construction. There is no price, no subtotal, no
/// delivery fee and no total here, so a client cannot propose one - the server reads the current
/// listing price and computes every amount. The buyer is not here either; it comes from the
/// access token.</para>
/// <para>Items are supplied explicitly rather than read from the stored cart. Checkout and cart
/// are separate concerns, and the cart becomes a thin layer that posts its contents here.</para>
/// </remarks>
public sealed record CheckoutRequest
{
    [Required]
    [MinLength(1, ErrorMessage = "A checkout needs at least one item.")]
    [MaxLength(50, ErrorMessage = "A checkout may contain at most 50 distinct listings.")]
    public IReadOnlyList<CheckoutItemRequest> Items { get; init; } = [];

    /// <summary>
    /// One of the buyer's saved addresses. Its values are copied into each order; no foreign key
    /// is created, so editing or deleting the address later cannot rewrite a placed order.
    /// </summary>
    [Required]
    public long AddressId { get; init; }

    [Required]
    public PaymentMethod PaymentMethod { get; init; }

    [StringLength(1000)]
    public string? BuyerNotes { get; init; }
}

/// <summary>
/// What one checkout produced: the orders it created, the payment covering them, and where to
/// send the buyer next if the method needs it.
/// </summary>
public sealed record CheckoutResultDto
{
    public required Guid CheckoutId { get; init; }
    public required IReadOnlyList<OrderSummaryDto> Orders { get; init; }
    public required PaymentDto Payment { get; init; }

    /// <summary>Sum of every order's total. What the buyer pays in one transaction.</summary>
    public required decimal GrandTotal { get; init; }

    /// <summary>Where to send the buyer, when the payment method needs a redirect.</summary>
    public string? RedirectUrl { get; init; }

    /// <summary>True when this response replayed an earlier identical checkout rather than creating one.</summary>
    public required bool WasReplayed { get; init; }
}

// ---- orders ------------------------------------------------------------------------

public sealed record OrderItemDto
{
    public required long Id { get; init; }

    /// <summary>The listing this came from. It may since have been archived; the order still reads.</summary>
    public required Guid ListingId { get; init; }
    public required Guid BookId { get; init; }

    /// <summary>Snapshotted at purchase. Not read from the book, which may have changed.</summary>
    public required string BookTitle { get; init; }
    public string? BookAuthors { get; init; }
    public required BookCondition Condition { get; init; }

    /// <summary>The price actually paid, snapshotted. Never the listing's current price.</summary>
    public required decimal UnitPrice { get; init; }
    public required int Quantity { get; init; }
    public required decimal LineTotal { get; init; }
}

public sealed record OrderSummaryDto
{
    public required Guid Id { get; init; }
    public required string OrderNumber { get; init; }
    public required Guid CheckoutId { get; init; }
    public required Guid SellerId { get; init; }
    public required OrderStatus Status { get; init; }
    public required decimal Subtotal { get; init; }
    public required decimal DeliveryFee { get; init; }
    public required decimal Total { get; init; }
    public required PaymentMethod PaymentMethod { get; init; }
    public required int ItemCount { get; init; }
    public required DateTime PlacedAt { get; init; }
}

/// <summary>One order in full, including its lines and its history.</summary>
public sealed record OrderDetailDto
{
    public required Guid Id { get; init; }
    public required string OrderNumber { get; init; }
    public required Guid CheckoutId { get; init; }
    public required Guid BuyerId { get; init; }
    public required Guid SellerId { get; init; }
    public required OrderStatus Status { get; init; }

    public required IReadOnlyList<OrderItemDto> Items { get; init; }

    /// <summary>Copied at checkout. Still correct after the buyer edits or deletes the address.</summary>
    public required ShippingAddressDto ShipTo { get; init; }

    public required decimal Subtotal { get; init; }
    public required decimal DeliveryFee { get; init; }
    public required decimal Total { get; init; }
    public required PaymentMethod PaymentMethod { get; init; }

    public string? BuyerNotes { get; init; }
    public string? CancellationReason { get; init; }

    public required DateTime PlacedAt { get; init; }
    public DateTime? ConfirmedAt { get; init; }
    public DateTime? ShippedAt { get; init; }
    public DateTime? DeliveredAt { get; init; }
    public DateTime? ClosedAt { get; init; }

    /// <summary>Every status change, oldest first.</summary>
    public required IReadOnlyList<OrderEventDto> History { get; init; }

    /// <summary>The statuses the caller may move this order to right now.</summary>
    public required IReadOnlyList<OrderStatus> AvailableTransitions { get; init; }
}

public sealed record OrderEventDto
{
    public required OrderStatus FromStatus { get; init; }
    public required OrderStatus ToStatus { get; init; }
    public required string Actor { get; init; }
    public string? Reason { get; init; }
    public required DateTime CreatedAt { get; init; }
}

public sealed record ShippingAddressDto
{
    public required string RecipientName { get; init; }
    public required string PhoneNumber { get; init; }
    public required string AddressLine1 { get; init; }
    public string? AddressLine2 { get; init; }
    public required string City { get; init; }
    public string? District { get; init; }
    public string? PostalCode { get; init; }
}

public sealed record PaymentDto
{
    public required Guid Id { get; init; }
    public required PaymentMethod Method { get; init; }
    public required PaymentStatus Status { get; init; }
    public required decimal Amount { get; init; }
    public required string Currency { get; init; }
    public DateTime? InitiatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public string? FailureReason { get; init; }
}

/// <summary>A reason for a status change the caller is requesting.</summary>
public sealed record OrderTransitionRequest
{
    [StringLength(1000)]
    public string? Reason { get; init; }
}

/// <summary>Filters for a buyer's or seller's order list.</summary>
public sealed record OrderQuery
{
    public OrderStatus? Status { get; init; }

    private readonly int page = 1;

    public int Page
    {
        get => page;
        init => page = value < 1 ? 1 : value;
    }

    private readonly int pageSize = 20;

    public int PageSize
    {
        get => pageSize;
        init => pageSize = value switch
        {
            <= 0 => 20,
            > 100 => 100,
            _ => value,
        };
    }
}

// ---- addresses ---------------------------------------------------------------------

public sealed record AddressDto
{
    public required long Id { get; init; }
    public required string RecipientName { get; init; }
    public required string PhoneNumber { get; init; }
    public required string AddressLine1 { get; init; }
    public string? AddressLine2 { get; init; }
    public required string City { get; init; }
    public string? District { get; init; }
    public string? PostalCode { get; init; }
    public required bool IsDefault { get; init; }
}

public sealed record SaveAddressRequest
{
    [Required(AllowEmptyStrings = false)]
    [StringLength(200, MinimumLength = 1)]
    public string RecipientName { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    [StringLength(30, MinimumLength = 5)]
    public string PhoneNumber { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    [StringLength(250, MinimumLength = 1)]
    public string AddressLine1 { get; init; } = string.Empty;

    [StringLength(250)]
    public string? AddressLine2 { get; init; }

    [Required(AllowEmptyStrings = false)]
    [StringLength(120, MinimumLength = 1)]
    public string City { get; init; } = string.Empty;

    [StringLength(120)]
    public string? District { get; init; }

    [StringLength(20)]
    public string? PostalCode { get; init; }

    public bool IsDefault { get; init; }
}
