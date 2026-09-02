using System.ComponentModel.DataAnnotations;

namespace Marketplace.Api.Dtos;

/// <summary>How a catalogue result set is ordered.</summary>
public enum BookSort
{
    /// <summary>Newest catalogue entries first. The default.</summary>
    Newest = 0,
    Title = 1,
    TitleDescending = 2,
    Oldest = 3,

    /// <summary>Most offers first, then newest. Useful once the catalogue has depth.</summary>
    MostOffers = 4,
}

/// <summary>
/// Filters for the book catalogue.
/// </summary>
/// <remarks>
/// <para><b>Book filters only.</b> Price, condition, seller and availability describe an offer,
/// not a work, and belong on the listings endpoint. Mixing them in here is what produced the
/// legacy schema where one row was simultaneously the book and one person's copy of it.</para>
///
/// <para>Page size is clamped rather than trusted. A client asking for a million rows gets
/// <see cref="MaxPageSize"/>, so the catalogue cannot be scraped in one request or used to
/// exhaust the server's memory.</para>
/// </remarks>
public sealed record BookQuery
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int MaxSearchLength = 200;

    /// <summary>Free text matched against title, subtitle, authors and publisher.</summary>
    [StringLength(MaxSearchLength)]
    public string? Search { get; init; }

    /// <summary>Author name. Matched on the normalised form, so punctuation does not matter.</summary>
    [StringLength(200)]
    public string? Author { get; init; }

    /// <summary>ISBN-10 or ISBN-13. Hyphens and spaces are ignored.</summary>
    [StringLength(17)]
    public string? Isbn { get; init; }

    public int? CategoryId { get; init; }

    /// <summary>Category slug, as an alternative to <see cref="CategoryId"/> for clean URLs.</summary>
    [StringLength(140)]
    public string? Category { get; init; }

    /// <summary>Include books in descendant categories. Only meaningful with a category filter.</summary>
    public bool IncludeSubcategories { get; init; }

    public BookSort Sort { get; init; } = BookSort.Newest;

    private readonly int page = 1;

    /// <summary>One-based. Values below 1 are treated as 1.</summary>
    public int Page
    {
        get => page;
        init => page = value < 1 ? 1 : value;
    }

    private readonly int pageSize = DefaultPageSize;

    /// <summary>Clamped to <see cref="MaxPageSize"/>; a non-positive value falls back to the default.</summary>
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
}
