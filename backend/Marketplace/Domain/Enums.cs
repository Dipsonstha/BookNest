using System.Text.Json.Serialization;

namespace Marketplace.Domain;

// Every enum here is annotated [JsonConverter(typeof(JsonStringEnumConverter))] so the API
// speaks names rather than numbers: "Good", not 4. A client then needs no lookup table, and it
// matches the query-string binder, which already accepts names - without it a request body and
// a query string would disagree about how to spell the same value.
//
// Annotated per enum rather than through global JSON options deliberately. The CMS shares this
// application and returns JSON from its own admin endpoints; a global converter would change
// how those serialise, and the CMS is frozen behaviour.

/// <summary>
/// The physical condition of the copy a seller is offering. Stored as a byte so the values
/// are stable in the database; the legacy system used free text, which made filtering by
/// condition impossible.
/// </summary>
// Serialised by name. See the note on JSON enum handling at the top of this file.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BookCondition : byte
{
    New = 1,
    LikeNew = 2,
    VeryGood = 3,
    Good = 4,
    Acceptable = 5,
}

/// <summary>
/// Where a listing sits in its lifecycle. One field, not two: a separate moderation flag
/// alongside a lifecycle flag permits states that make no sense, such as published and
/// rejected at once.
/// </summary>
/// <remarks>
/// <para><see cref="Approved"/> and <see cref="Published"/> are deliberately distinct.
/// Approved means moderation passed; Published means the listing is live and purchasable.
/// Keeping them apart lets a seller take a listing off sale and put it back without
/// re-entering the moderation queue.</para>
/// <para>Sold out is <em>not</em> a status. It is derived from
/// <c>Status == Published &amp;&amp; QuantityAvailable == 0</c>, because a stored flag would
/// drift out of step with the quantity every time an order was placed or cancelled.</para>
/// </remarks>
// Serialised by name. See the note on JSON enum handling at the top of this file.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ListingStatus : byte
{
    /// <summary>Seller is still editing. Never visible to buyers.</summary>
    Draft = 1,

    /// <summary>Submitted and waiting in the moderation queue.</summary>
    PendingModeration = 2,

    /// <summary>Moderation passed but not currently on sale — either awaiting publication
    /// or taken off sale by the seller.</summary>
    Approved = 3,

    /// <summary>Live. The only status a buyer can purchase from.</summary>
    Published = 4,

    /// <summary>A moderator asked for changes. Returns to <see cref="Draft"/> for editing.</summary>
    ChangesRequested = 5,

    /// <summary>A moderator refused it. Terminal unless the seller edits and resubmits.</summary>
    Rejected = 6,

    /// <summary>A moderator took it off sale after publication. Only a moderator can lift this.</summary>
    Suspended = 7,

    /// <summary>Withdrawn by the seller. Terminal, and kept so existing orders still resolve.</summary>
    Archived = 8,
}

/// <summary>What a moderator decided. Recorded on every moderation action.</summary>
// Serialised by name. See the note on JSON enum handling at the top of this file.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ModerationDecision : byte
{
    Approved = 1,
    Rejected = 2,
    ChangesRequested = 3,
    Suspended = 4,
    Reinstated = 5,
}

/// <summary>
/// One seller's order. A checkout spanning several sellers produces one order per seller,
/// linked by <c>CheckoutId</c>, because fulfilment, shipping and cancellation are all
/// per-seller decisions.
/// </summary>
// Serialised by name. See the note on JSON enum handling at the top of this file.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderStatus : byte
{
    /// <summary>Created, stock reserved, awaiting payment or seller acceptance.</summary>
    Pending = 1,

    /// <summary>Payment settled (or cash on delivery accepted). The sale is committed.</summary>
    Confirmed = 2,

    /// <summary>Seller is preparing the parcel.</summary>
    Processing = 3,

    Shipped = 4,
    Delivered = 5,

    /// <summary>Called off before dispatch, by buyer, seller or a failed payment. Stock released.</summary>
    Cancelled = 6,

    /// <summary>Seller declined the order. Stock released.</summary>
    Rejected = 7,

    /// <summary>Money returned after delivery. Stock is not restored automatically.</summary>
    Refunded = 8,
}

/// <summary>How the buyer chose to pay.</summary>
// Serialised by name. See the note on JSON enum handling at the top of this file.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMethod : byte
{
    CashOnDelivery = 1,
    Khalti = 2,
}

/// <summary>
/// Payment lifecycle. <see cref="Succeeded"/> is only ever written after the provider has
/// confirmed the transaction; nothing in the system may assume success.
/// </summary>
// Serialised by name. See the note on JSON enum handling at the top of this file.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentStatus : byte
{
    /// <summary>Recorded, nothing attempted yet. Cash on delivery sits here until delivery.</summary>
    Pending = 1,

    /// <summary>Handed off to the provider and awaiting its verdict.</summary>
    Initiated = 2,

    /// <summary>Confirmed by the provider, or cash collected on delivery.</summary>
    Succeeded = 3,

    Failed = 4,
    Cancelled = 5,
    Refunded = 6,
}
