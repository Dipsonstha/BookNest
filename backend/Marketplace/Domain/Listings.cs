namespace Marketplace.Domain;

/// <summary>
/// One seller's offer to sell one book. The book says what the work is; the listing says who
/// is selling it, in what condition, at what price.
/// </summary>
public class Listing
{
    public long ListingId { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The selling user. This is <c>AppUser.UserID</c> — the CMS identity, not a marketplace
    /// copy of it. Deliberately not an EF navigation property: <c>AppUser</c> belongs to the
    /// CMS and is never mapped into this context.
    /// </summary>
    public Guid SellerUserId { get; set; }

    public long BookId { get; set; }
    public Book Book { get; set; } = null!;

    public BookCondition Condition { get; set; }

    /// <summary>Nepalese rupees. <c>decimal(10,2)</c> in the database — never a floating type.</summary>
    public decimal Price { get; set; }

    /// <summary>Copies still available. Guarded by a check constraint so the database itself
    /// refuses to go negative, which is the backstop against overselling.</summary>
    public int QuantityAvailable { get; set; }

    /// <summary>Copies delivered. Statistics and popularity ranking only.</summary>
    public int QuantitySold { get; set; }

    public ListingStatus Status { get; set; } = ListingStatus.Draft;

    /// <summary>Seller's note about this particular copy — highlighting, missing dust jacket.</summary>
    public string? SellerNotes { get; set; }

    /// <summary>Free text, e.g. "Kathmandu". Not a structured address in V1.</summary>
    public string? LocationText { get; set; }

    public DateTime? SubmittedAt { get; set; }
    public DateTime? PublishedAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    /// <summary>Soft delete only. Orders reference listings, so rows are never removed.</summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>Optimistic concurrency. Two buyers checking out the last copy at the same
    /// moment cannot both succeed.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<ListingImage> Images { get; set; } = new List<ListingImage>();
    public ICollection<ListingModeration> ModerationHistory { get; set; } = new List<ListingModeration>();

    /// <summary>
    /// The single rule that decides whether a listing can be bought. Sold out is derived here
    /// rather than stored, so it can never disagree with the quantity.
    /// </summary>
    public bool IsPurchasable => Status == ListingStatus.Published
                                 && QuantityAvailable > 0
                                 && DeletedAt is null;
}

/// <summary>
/// An image belonging to a listing. The bytes live in the CMS media library and on disk; this
/// row only records which media item is used and in what order.
/// </summary>
/// <remarks>
/// Images are not stored in SQL Server. <c>AppMedias</c> plus the file system keeps the
/// database small and leaves the door open to object storage or a CDN later without a schema
/// change. The legacy system stored one bare filename per book and kept the uploader's
/// original name, so uploads silently overwrote each other.
/// </remarks>
public class ListingImage
{
    public long ListingImageId { get; set; }

    public long ListingId { get; set; }
    public Listing Listing { get; set; } = null!;

    /// <summary><c>AppMedias.MediaId</c>. Not an EF navigation — that table belongs to the CMS.</summary>
    public Guid MediaId { get; set; }

    public byte SortOrder { get; set; }

    /// <summary>Exactly one image per listing carries this, enforced by a filtered unique index.</summary>
    public bool IsPrimary { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// One moderation action. Append-only: rows are never updated or deleted, so the full history
/// of who decided what, when and why is always recoverable.
/// </summary>
public class ListingModeration
{
    public long ListingModerationId { get; set; }

    public long ListingId { get; set; }
    public Listing Listing { get; set; } = null!;

    /// <summary><c>AppUser.UserID</c> of the moderator.</summary>
    public Guid ModeratorUserId { get; set; }

    public ModerationDecision Decision { get; set; }

    /// <summary>Required for anything other than approval — the seller is shown this.</summary>
    public string? Reason { get; set; }

    public ListingStatus FromStatus { get; set; }
    public ListingStatus ToStatus { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// A record that a user looked at a listing. The only behavioural signal collected in V1, and
/// the basis of the "recently viewed" and category-affinity recommendations.
/// </summary>
public class ListingView
{
    public long ListingViewId { get; set; }

    /// <summary><c>AppUser.UserID</c>. Views are recorded only for signed-in users; anonymous
    /// browsing is not tracked.</summary>
    public Guid UserId { get; set; }

    public long ListingId { get; set; }
    public Listing Listing { get; set; } = null!;

    /// <summary>Denormalised from the listing so recommendation queries need no join.</summary>
    public long BookId { get; set; }

    public DateTime ViewedAt { get; set; }
}
