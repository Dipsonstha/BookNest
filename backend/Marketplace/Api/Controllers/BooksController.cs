using System.Security.Claims;
using Marketplace.Api.Dtos;
using Marketplace.Domain;
using Marketplace.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>
/// The book catalogue: works, not offers.
/// </summary>
/// <remarks>
/// <para><b>Reading is anonymous, writing is not.</b> Browsing the catalogue is the front door
/// of the marketplace and requiring a sign-in for it would be user-hostile with nothing to
/// protect - every field returned is public by nature.</para>
///
/// <para><b>Creating a book is restricted to catalogue administrators.</b> A book record is
/// shared by every seller offering that title, so letting any registered user write to it means
/// letting any registered user corrupt the catalogue for everyone: duplicate entries under
/// slightly different titles, wrong ISBNs merging unrelated works, vandalised descriptions. A
/// seller creates a <em>listing</em>; that is the record they own.</para>
///
/// <para><b>How a seller lists a book that is not yet catalogued</b> is a real workflow and it
/// is deliberately not implemented here. When listings are built, the seller submits the book
/// details alongside the listing, which creates a provisional catalogue entry that is only
/// published when a moderator approves the listing - so the same review that gates the offer
/// also gates the catalogue write. Building that path before listings exist would mean guessing
/// at its shape.</para>
///
/// <para>There is no delete. Books are referenced by listings and by completed orders, so
/// removal is a soft delete performed only when nothing references the row, and no case for it
/// exists yet. Exposing CRUD because an entity exists is how endpoints nobody needs become
/// endpoints somebody exploits.</para>
/// </remarks>
[ApiController]
[Route("api/books")]
// Deliberately no [Produces("application/json")]: it forces that content type onto *every*
// response, including the ValidationProblemDetails that [ApiController] generates for a failed
// model binding, so validation errors would arrive as application/json instead of
// application/problem+json and break the error contract the rest of the API keeps.
public sealed class BooksController : ControllerBase
{
    private readonly IBookCatalogService catalogue;

    public BooksController(IBookCatalogService catalogue)
    {
        this.catalogue = catalogue;
    }

    /// <summary>
    /// Searches the catalogue. Filters here describe the work - title, author, ISBN, category.
    /// Price, condition, seller and availability describe an offer and belong to listings.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<BookSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BookSummaryDto>>> Search(
        [FromQuery] BookQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await catalogue.SearchAsync(query, cancellationToken));
    }

    /// <summary>One book by its public identifier.</summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(BookDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookDetailDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var book = await catalogue.GetAsync(id, cancellationToken);

        // Thrown rather than returned so the response goes through the same problem-details
        // path as every other failure, carrying an errorCode and a traceId.
        return book is null ? throw new NotFoundException("Book", id) : Ok(book);
    }

    /// <summary>Adds a catalogue entry. Catalogue administrators only.</summary>
    [HttpPost]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme, Policy = MarketplacePolicies.CatalogueAdmin)]
    [ProducesResponseType(typeof(BookDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<BookDetailDto>> Create(
        [FromBody] CreateBookRequest request,
        CancellationToken cancellationToken)
    {
        var book = await catalogue.CreateAsync(request, CurrentUserId(), cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = book.Id }, book);
    }

    /// <summary>Replaces a catalogue entry. Catalogue administrators only.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme, Policy = MarketplacePolicies.CatalogueAdmin)]
    [ProducesResponseType(typeof(BookDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookDetailDto>> Update(
        Guid id,
        [FromBody] UpdateBookRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await catalogue.UpdateAsync(id, request, CurrentUserId(), cancellationToken));
    }

    /// <summary>
    /// The authenticated user's <c>AppUser.UserID</c>, taken from the token's subject claim.
    /// </summary>
    /// <remarks>
    /// Never read from the request body. The legacy application trusted a <c>user_id</c> form
    /// field and a value in localStorage, which meant any caller could act as anyone.
    /// </remarks>
    private Guid CurrentUserId()
    {
        var subject = User.FindFirst("sub")?.Value
                      ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(subject, out var userId)
            ? userId
            : throw new ForbiddenException("The access token does not identify a user.");
    }
}
