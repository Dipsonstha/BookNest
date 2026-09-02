using System.ComponentModel.DataAnnotations;

namespace Marketplace.Api.Dtos;

/// <summary>
/// A book as it appears in a catalogue listing or search result.
/// </summary>
/// <remarks>
/// <para>Deliberately not the EF entity. Exposing <c>Book</c> directly would publish the
/// sequential primary key, the soft-delete timestamp, the row version and the maintained
/// <c>SearchText</c> column, none of which a client should see or depend on.</para>
///
/// <para><see cref="OfferCount"/> and <see cref="LowestPrice"/> are a read-only projection over
/// published listings. They are the point of separating book from listing - one catalogue entry,
/// several competing offers - and a catalogue that could not say "3 offers from NPR 700" would
/// be useless. No listing management is implied; that is the next step.</para>
/// </remarks>
public sealed record BookSummaryDto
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

    /// <summary>How many published listings with stock currently offer this book.</summary>
    public required int OfferCount { get; init; }

    /// <summary>The cheapest published, in-stock offer, or null when nothing is for sale.</summary>
    public decimal? LowestPrice { get; init; }
}

/// <summary>A single book, with the fields only its own page needs.</summary>
public sealed record BookDetailDto
{
    public required Guid Id { get; init; }
    public required string Slug { get; init; }
    public required string Title { get; init; }
    public string? Subtitle { get; init; }
    public required IReadOnlyList<string> Authors { get; init; }
    public string? Isbn13 { get; init; }
    public string? Isbn10 { get; init; }
    public string? Publisher { get; init; }
    public string? Edition { get; init; }
    public string? LanguageCode { get; init; }
    public short? PublicationYear { get; init; }
    public string? Description { get; init; }
    public Guid? CoverMediaId { get; init; }
    public required BookCategoryDto Category { get; init; }
    public required int OfferCount { get; init; }
    public decimal? LowestPrice { get; init; }
    public required DateTime CreatedAt { get; init; }
}

public sealed record BookCategoryDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string Slug { get; init; }
}

/// <summary>
/// Creates a canonical catalogue entry. Restricted to catalogue administrators - see
/// <c>BooksController</c> for why a seller does not reach this.
/// </summary>
public sealed record CreateBookRequest
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "A title is required.")]
    [StringLength(400, MinimumLength = 1)]
    public string Title { get; init; } = string.Empty;

    [StringLength(400)]
    public string? Subtitle { get; init; }

    /// <summary>
    /// At least one author. Names are matched case- and punctuation-insensitively against the
    /// existing author list, so the same person does not become two records.
    /// </summary>
    [Required]
    [MinLength(1, ErrorMessage = "At least one author is required.")]
    [MaxLength(20, ErrorMessage = "A book may credit at most 20 authors.")]
    public IReadOnlyList<string> Authors { get; init; } = [];

    /// <summary>
    /// Optional. Second-hand books frequently pre-date ISBNs or have lost the barcode, so this
    /// is never required - but when supplied it must be a real ISBN-13.
    /// </summary>
    [StringLength(17)]
    public string? Isbn13 { get; init; }

    [StringLength(13)]
    public string? Isbn10 { get; init; }

    [StringLength(200)]
    public string? Publisher { get; init; }

    [StringLength(100)]
    public string? Edition { get; init; }

    [StringLength(8)]
    public string? LanguageCode { get; init; }

    public short? PublicationYear { get; init; }

    [StringLength(4000)]
    public string? Description { get; init; }

    public Guid? CoverMediaId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "A category is required.")]
    public int CategoryId { get; init; }
}

/// <summary>Updates a catalogue entry. Same shape as creation; every field is replaced.</summary>
public sealed record UpdateBookRequest
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "A title is required.")]
    [StringLength(400, MinimumLength = 1)]
    public string Title { get; init; } = string.Empty;

    [StringLength(400)]
    public string? Subtitle { get; init; }

    [Required]
    [MinLength(1, ErrorMessage = "At least one author is required.")]
    [MaxLength(20, ErrorMessage = "A book may credit at most 20 authors.")]
    public IReadOnlyList<string> Authors { get; init; } = [];

    [StringLength(17)]
    public string? Isbn13 { get; init; }

    [StringLength(13)]
    public string? Isbn10 { get; init; }

    [StringLength(200)]
    public string? Publisher { get; init; }

    [StringLength(100)]
    public string? Edition { get; init; }

    [StringLength(8)]
    public string? LanguageCode { get; init; }

    public short? PublicationYear { get; init; }

    [StringLength(4000)]
    public string? Description { get; init; }

    public Guid? CoverMediaId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "A category is required.")]
    public int CategoryId { get; init; }
}
