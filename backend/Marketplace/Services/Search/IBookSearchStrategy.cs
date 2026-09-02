using Marketplace.Api.Dtos;
using Marketplace.Domain;

namespace Marketplace.Services.Search;

/// <summary>
/// Applies the text-matching part of a catalogue query.
/// </summary>
/// <remarks>
/// <para>The seam that lets search be replaced without touching the service, the controller or
/// the DTOs. Everything else about a query - category, pagination, sorting, projection - is
/// ordinary relational work and stays in <c>BookCatalogService</c>; only the text match is
/// pluggable, because only the text match has a plausible reason to change.</para>
///
/// <para>V1 is <see cref="SqlBookSearchStrategy"/>, matching a maintained <c>SearchText</c>
/// column. SQL Server full-text search is not installed on the target instance, and no external
/// search service is warranted at this catalogue size. Swapping in a full-text or external
/// implementation later means adding a class and changing one registration.</para>
///
/// <para>Returning <see cref="IQueryable{T}"/> rather than a materialised list is deliberate:
/// filtering, counting, ordering and paging must all still compose into a single SQL statement.
/// An implementation that cannot express itself in the query - an external index, say - would
/// return the matching book ids and the service would filter on those instead.</para>
/// </remarks>
public interface IBookSearchStrategy
{
    /// <summary>
    /// Narrows <paramref name="books"/> to those matching the query's text criteria. Returns the
    /// source unchanged when no text filter is present.
    /// </summary>
    IQueryable<Book> Apply(IQueryable<Book> books, BookQuery query);

    /// <summary>
    /// Builds the value stored in <c>Book.SearchText</c>. Called whenever a book or its authors
    /// change, so the stored text and the matching rules always come from the same place.
    /// </summary>
    string BuildSearchText(string title, string? subtitle, IEnumerable<string> authors, string? publisher);
}
