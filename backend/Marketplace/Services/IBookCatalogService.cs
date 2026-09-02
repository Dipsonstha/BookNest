using Marketplace.Api.Dtos;

namespace Marketplace.Services;

/// <summary>
/// The book catalogue: the canonical record of a work, independent of anyone selling it.
/// </summary>
public interface IBookCatalogService
{
    Task<PagedResult<BookSummaryDto>> SearchAsync(BookQuery query, CancellationToken cancellationToken = default);

    /// <summary>The book with this public identifier, or null when it does not exist or is deleted.</summary>
    Task<BookDetailDto?> GetAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a catalogue entry.
    /// </summary>
    /// <exception cref="Domain.BusinessRuleException">The request violates a catalogue rule.</exception>
    /// <exception cref="Domain.ConflictException">A book with the same ISBN-13 already exists.</exception>
    /// <exception cref="Domain.NotFoundException">The category does not exist.</exception>
    Task<BookDetailDto> CreateAsync(CreateBookRequest request, Guid actingUserId, CancellationToken cancellationToken = default);

    /// <summary>Replaces a catalogue entry.</summary>
    /// <exception cref="Domain.NotFoundException">The book or the category does not exist.</exception>
    Task<BookDetailDto> UpdateAsync(Guid publicId, UpdateBookRequest request, Guid actingUserId, CancellationToken cancellationToken = default);
}
