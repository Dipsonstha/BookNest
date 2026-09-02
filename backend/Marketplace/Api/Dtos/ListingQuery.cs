using System.ComponentModel.DataAnnotations;
using Marketplace.Domain;

namespace Marketplace.Api.Dtos;

/// <summary>How a set of offers is ordered.</summary>
public enum ListingSort
{
    /// <summary>Most recently published first. The default.</summary>
    Newest = 0,
    PriceLowToHigh = 1,
    PriceHighToLow = 2,

    /// <summary>Best condition first: New, then Like New, and so on.</summary>
    ConditionBest = 3,
}

/// <summary>
/// Filters for browsing offers.
/// </summary>
/// <remarks>
/// <para>Two kinds of filter, kept distinct because the entities are:
/// <see cref="Condition"/>, <see cref="MinPrice"/>, <see cref="MaxPrice"/>,
/// <see cref="SellerId"/> and availability describe the <em>offer</em>;
/// <see cref="Search"/>, <see cref="Author"/>, <see cref="Isbn"/> and the category describe the
/// <em>book</em> and are applied through the relationship rather than duplicated onto
/// <c>MktListing</c>.</para>
///
/// <para>Paging follows the policy set for the catalogue in Step 7: the same default, the same
/// ceiling, clamped on the server rather than trusted.</para>
/// </remarks>
public sealed record ListingQuery
{
    public const int DefaultPageSize = BookQuery.DefaultPageSize;
    public const int MaxPageSize = BookQuery.MaxPageSize;

    // ---- offer-level filters -------------------------------------------------------

    /// <summary>Only offers of this book, by its public identifier.</summary>
    public Guid? BookId { get; init; }

    public BookCondition? Condition { get; init; }

    /// <summary>Only this seller's offers, by <c>AppUser.UserID</c>.</summary>
    public Guid? SellerId { get; init; }

    [Range(0, 99_999_999.99)]
    public decimal? MinPrice { get; init; }

    [Range(0, 99_999_999.99)]
    public decimal? MaxPrice { get; init; }

    /// <summary>
    /// Include published offers that are out of stock. Off by default: a sold-out copy is not
    /// something a buyer can act on, so it does not belong in a browse result unless asked for.
    /// </summary>
    public bool IncludeSoldOut { get; init; }

    // ---- book-level filters, applied through the relationship ----------------------

    [StringLength(BookQuery.MaxSearchLength)]
    public string? Search { get; init; }

    [StringLength(200)]
    public string? Author { get; init; }

    [StringLength(17)]
    public string? Isbn { get; init; }

    public int? CategoryId { get; init; }

    [StringLength(140)]
    public string? Category { get; init; }

    public bool IncludeSubcategories { get; init; }

    // ---- paging and ordering -------------------------------------------------------

    public ListingSort Sort { get; init; } = ListingSort.Newest;

    private readonly int page = 1;

    public int Page
    {
        get => page;
        init => page = value < 1 ? 1 : value;
    }

    private readonly int pageSize = DefaultPageSize;

    public int PageSize
    {
        get => pageSize;
        init => pageSize = value switch
        {
            <= 0 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            _ => value,
        };
    }

    /// <summary>Projects the book-level filters onto a <see cref="BookQuery"/> so the catalogue's
    /// search implementation is reused rather than reimplemented here.</summary>
    internal BookQuery ToBookQuery() => new()
    {
        Search = Search,
        Author = Author,
        Isbn = Isbn,
        CategoryId = CategoryId,
        Category = Category,
        IncludeSubcategories = IncludeSubcategories,
    };

    /// <summary>True when any book-level filter is present.</summary>
    internal bool HasBookFilters =>
        !string.IsNullOrWhiteSpace(Search)
        || !string.IsNullOrWhiteSpace(Author)
        || !string.IsNullOrWhiteSpace(Isbn)
        || CategoryId is not null
        || !string.IsNullOrWhiteSpace(Category);
}

/// <summary>Filters for a seller's own listings, where every status is visible.</summary>
public sealed record MyListingQuery
{
    public ListingStatus? Status { get; init; }

    public ListingSort Sort { get; init; } = ListingSort.Newest;

    private readonly int page = 1;

    public int Page
    {
        get => page;
        init => page = value < 1 ? 1 : value;
    }

    private readonly int pageSize = ListingQuery.DefaultPageSize;

    public int PageSize
    {
        get => pageSize;
        init => pageSize = value switch
        {
            <= 0 => ListingQuery.DefaultPageSize,
            > ListingQuery.MaxPageSize => ListingQuery.MaxPageSize,
            _ => value,
        };
    }
}
