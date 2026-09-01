namespace Marketplace.Domain;

/// <summary>
/// A book as a work, independent of anyone selling it. Several sellers offering the same
/// title share one row here and have their own <see cref="Listing"/> each.
/// </summary>
/// <remarks>
/// The legacy schema had a single <c>book</c> table that was simultaneously the work and one
/// seller's offer. That is why the old system could not show competing offers, could not
/// deduplicate by ISBN, and could not search across a catalogue.
/// </remarks>
public class Book
{
    public long BookId { get; set; }

    /// <summary>Exposed in URLs and API responses instead of the sequential key, which would
    /// otherwise leak catalogue size and invite enumeration.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>URL segment, e.g. <c>clean-code-robert-c-martin</c>. Unique.</summary>
    public string Slug { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }

    /// <summary>Digits only, no hyphens, so equality is meaningful. Unique when present.</summary>
    public string? Isbn13 { get; set; }
    public string? Isbn10 { get; set; }

    public string? Publisher { get; set; }
    public string? Edition { get; set; }

    /// <summary>ISO 639-1, e.g. <c>en</c>, <c>ne</c>.</summary>
    public string? LanguageCode { get; set; }

    public short? PublicationYear { get; set; }
    public string? Description { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    /// <summary>Cover art, held in the CMS media library (<c>AppMedias.MediaId</c>).</summary>
    public Guid? CoverMediaId { get; set; }

    /// <summary>
    /// Title, subtitle, authors and publisher folded to lower case and stripped of
    /// punctuation, maintained whenever the book or its authors change.
    /// </summary>
    /// <remarks>
    /// Full-text search is not installed on this SQL Server instance, so search runs against
    /// this column. It is a single maintained column rather than a runtime join so the search
    /// path stays one indexable predicate, and so swapping in a full-text index later changes
    /// only the query.
    /// </remarks>
    public string SearchText { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    /// <summary>Soft delete. A book is never removed while listings or orders reference it.</summary>
    public DateTime? DeletedAt { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<BookAuthor> Authors { get; set; } = new List<BookAuthor>();
    public ICollection<Listing> Listings { get; set; } = new List<Listing>();
}

/// <summary>
/// A distinct author. Normalised rather than held as a string on <see cref="Book"/> so that
/// "books by this author" is an exact key lookup instead of a fuzzy text match — which is
/// what the author-affinity recommendation signal needs to be trustworthy.
/// </summary>
public class Author
{
    public long AuthorId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Lower-cased, punctuation and extra whitespace removed. Unique, so
    /// "J.K. Rowling" and "JK Rowling" resolve to one author.</summary>
    public string NormalizedName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public ICollection<BookAuthor> Books { get; set; } = new List<BookAuthor>();
}

/// <summary>Join between book and author, ordered so "first author" is meaningful.</summary>
public class BookAuthor
{
    public long BookId { get; set; }
    public Book Book { get; set; } = null!;

    public long AuthorId { get; set; }
    public Author Author { get; set; } = null!;

    /// <summary>Zero-based position in the credit list.</summary>
    public byte Ordinal { get; set; }
}

/// <summary>
/// A book category, self-referencing so a tree of any depth is possible.
/// </summary>
/// <remarks>
/// <para><b>Why this is not <c>AppCategory</c>.</b> The CMS table has a usable shape, and my
/// earlier reports recommended reusing it. Two of the approved decisions overrule that:
/// the marketplace gets its own <c>MarketplaceDbContext</c>, and EF Core maps
/// <c>Mkt*</c> tables only. Mapping <c>AppCategory</c> into this context would breach both.</para>
/// <para>Reusing it also buys less than it appears. <c>AppCategory</c> has no controller and
/// no view anywhere in the CMS, so no administration screen would come for free; its twenty
/// rows are a jewellery shop's categories, so no data would carry over; and its hierarchy is
/// inconsistent, with one row naming itself as its own parent. A marketplace-owned table with
/// a slug and a clean tree costs one table and removes all three problems.</para>
/// </remarks>
public class Category
{
    public int CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>URL segment, unique across the whole tree.</summary>
    public string Slug { get; set; } = string.Empty;

    public int? ParentCategoryId { get; set; }
    public Category? ParentCategory { get; set; }

    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Category> Children { get; set; } = new List<Category>();
    public ICollection<Book> Books { get; set; } = new List<Book>();
}
