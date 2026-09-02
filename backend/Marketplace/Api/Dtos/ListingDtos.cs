using System.ComponentModel.DataAnnotations;
using Marketplace.Domain;

namespace Marketplace.Api.Dtos;

/// <summary>
/// The book a listing offers, reduced to what rendering an offer actually needs.
/// </summary>
/// <remarks>
/// Not the whole <c>MktBook</c> graph. A listing card shows the title, who wrote it and a cover;
/// the description, edition, language and publisher belong to the book's own page, which the
/// client reaches through <see cref="Id"/>.
/// </remarks>
public sealed record ListingBookDto
{
    public required Guid Id { get; init; }
    public required string Slug { get; init; }
    public required string Title { get; init; }
    public string? Subtitle { get; init; }
    public required IReadOnlyList<string> Authors { get; init; }
    public string? Isbn13 { get; init; }
    public short? PublicationYear { get; init; }
    public Guid? CoverMediaId { get; init; }
    public required BookCategoryDto Category { get; init; }
}

/// <summary>One seller's offer, as it appears in a browse or search result.</summary>
/// <remarks>
/// <para><see cref="SellerId"/> is the seller's <c>AppUser.UserID</c> and is the only seller
/// information exposed. A display name would mean reading <c>AppUser</c>, which this context
/// deliberately does not map, and the identity adapter that will read it does not exist yet.
/// Returning an opaque id now keeps the contract stable when it does.</para>
/// </remarks>
public sealed record ListingSummaryDto
{
    public required Guid Id { get; init; }
    public required Guid SellerId { get; init; }
    public required ListingBookDto Book { get; init; }
    public required BookCondition Condition { get; init; }
    public required decimal Price { get; init; }
    public required int QuantityAvailable { get; init; }

    /// <summary>False when the offer is published but out of stock.</summary>
    public required bool IsAvailable { get; init; }

    public string? LocationText { get; init; }
    public DateTime? PublishedAt { get; init; }
}

/// <summary>A single offer in full.</summary>
public sealed record ListingDetailDto
{
    public required Guid Id { get; init; }
    public required Guid SellerId { get; init; }
    public required ListingBookDto Book { get; init; }
    public required BookCondition Condition { get; init; }
    public required decimal Price { get; init; }
    public required int QuantityAvailable { get; init; }
    public required bool IsAvailable { get; init; }
    public string? SellerNotes { get; init; }
    public string? LocationText { get; init; }

    /// <summary>
    /// Present only when the caller owns the listing. Its lifecycle position is the seller's
    /// business; a buyer sees an offer, not a workflow.
    /// </summary>
    public ListingStatus? Status { get; init; }

    /// <summary>Owner-only. How many copies have been delivered.</summary>
    public int? QuantitySold { get; init; }

    /// <summary>
    /// Ordered images. Always empty for now - listing image upload goes through the CMS media
    /// library and is not part of this step. The field exists so the contract does not change
    /// when it arrives.
    /// </summary>
    public required IReadOnlyList<Guid> ImageMediaIds { get; init; }

    public DateTime? PublishedAt { get; init; }
    public required DateTime CreatedAt { get; init; }
}

/// <summary>
/// Creates an offer against an existing catalogue book.
/// </summary>
/// <remarks>
/// <para>Every protected field is absent by construction rather than ignored: there is no
/// seller, status, quantity-sold, timestamp or identifier property here, so a client cannot
/// send one. The seller comes from the access token; the status is always Draft.</para>
/// <para>There is no book metadata here either. A listing references a catalogue entry, it
/// does not create or amend one - see <c>ListingsController</c> for what happens when a seller
/// wants to list a book that is not catalogued.</para>
/// </remarks>
public sealed record CreateListingRequest
{
    /// <summary>Public identifier of an existing, non-deleted <c>MktBook</c>.</summary>
    [Required]
    public Guid BookId { get; init; }

    [Required]
    public BookCondition Condition { get; init; }

    /// <summary>Nepalese rupees. Must be positive; the database enforces it too.</summary>
    [Range(0.01, 99_999_999.99, ErrorMessage = "Price must be greater than zero.")]
    public decimal Price { get; init; }

    /// <summary>Copies for sale. At least one - an offer of nothing is not an offer.</summary>
    [Range(1, 10_000, ErrorMessage = "Quantity must be between 1 and 10,000.")]
    public int QuantityAvailable { get; init; }

    [StringLength(2000)]
    public string? SellerNotes { get; init; }

    [StringLength(200)]
    public string? LocationText { get; init; }
}

/// <summary>
/// Amends an offer. The book cannot change - a different book is a different offer.
/// </summary>
public sealed record UpdateListingRequest
{
    [Required]
    public BookCondition Condition { get; init; }

    [Range(0.01, 99_999_999.99, ErrorMessage = "Price must be greater than zero.")]
    public decimal Price { get; init; }

    /// <summary>Zero is allowed here, and means temporarily out of stock.</summary>
    [Range(0, 10_000, ErrorMessage = "Quantity must be between 0 and 10,000.")]
    public int QuantityAvailable { get; init; }

    [StringLength(2000)]
    public string? SellerNotes { get; init; }

    [StringLength(200)]
    public string? LocationText { get; init; }
}

/// <summary>A moderator's decision on a listing.</summary>
public sealed record ModerateListingRequest
{
    [Required]
    public ModerationDecision Decision { get; init; }

    /// <summary>
    /// Required for anything but approval, and shown to the seller. The state machine enforces
    /// this too; validating here produces a better message.
    /// </summary>
    [StringLength(1000)]
    public string? Reason { get; init; }
}
