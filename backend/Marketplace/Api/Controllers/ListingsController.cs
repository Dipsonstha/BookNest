using System.Security.Claims;
using Marketplace.Api.Dtos;
using Marketplace.Domain;
using Marketplace.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>
/// Seller offers: one user's copy of a catalogue book, at a condition and a price.
/// </summary>
/// <remarks>
/// <para><b>Any authenticated user may create a listing.</b> BookNest is consumer to consumer,
/// so there is no seller role to grant - everyone both buys and sells. What is checked instead,
/// on every write, is ownership: the acting user's id from the token against
/// <c>MktListing.SellerUserId</c>. The legacy application had neither check, and
/// <c>deleteBook.php</c> would delete anyone's listing for anyone who asked.</para>
///
/// <para><b>Listing a book that is not catalogued is refused, not improvised.</b> A missing book
/// returns 404 rather than silently creating a catalogue record: <c>MktBook</c> is shared by
/// every seller of that title, and letting a listing write to it is how a catalogue fills with
/// near-duplicate entries. Adding a book is the catalogue-admin workflow from Step 7. The
/// eventual seller-facing path - book details submitted with the listing and published by the
/// same moderation that approves the offer - needs the moderation queue to exist first.</para>
///
/// <para><b>There is no hard delete.</b> <c>MktOrderItem</c> references <c>MktListing</c> with
/// <c>ON DELETE NO ACTION</c>, so a sold listing cannot be removed and should not be - an order
/// must still resolve what was bought. <c>DELETE</c> archives instead, which is the withdrawal
/// semantic the approved lifecycle already defines.</para>
///
/// <para>Lifecycle moves are named operations rather than a status field a client can set,
/// because "submit for review" and "take off sale" are different acts with different rules, and
/// a generic status setter would have to re-derive which is which.</para>
/// </remarks>
[ApiController]
[Route("api/listings")]
// No [Produces]: it would override the content type of ValidationProblemDetails and break the
// problem+json error contract. See BooksController.
public sealed class ListingsController : ControllerBase
{
    private readonly IListingService listings;

    public ListingsController(IListingService listings)
    {
        this.listings = listings;
    }

    // ---- public ---------------------------------------------------------------------

    /// <summary>Browses published offers.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ListingSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ListingSummaryDto>>> Search(
        [FromQuery] ListingQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await listings.SearchAsync(query, cancellationToken));
    }

    /// <summary>
    /// One offer. Published offers are visible to anyone; a seller additionally sees their own
    /// listings in any status, with the owner-only fields filled in.
    /// </summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ListingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ListingDetailDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var listing = await listings.GetAsync(id, OptionalUserId(), cancellationToken);

        return listing is null ? throw new NotFoundException("Listing", id) : Ok(listing);
    }

    // ---- seller ---------------------------------------------------------------------

    /// <summary>The caller's own listings, in every status.</summary>
    [HttpGet("mine")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(PagedResult<ListingDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<ListingDetailDto>>> Mine(
        [FromQuery] MyListingQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await listings.GetMineAsync(CurrentUserId(), query, cancellationToken));
    }

    /// <summary>Creates an offer, owned by the caller and starting as a draft.</summary>
    [HttpPost]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(ListingDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ListingDetailDto>> Create(
        [FromBody] CreateListingRequest request,
        CancellationToken cancellationToken)
    {
        var listing = await listings.CreateAsync(request, CurrentUserId(), cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = listing.Id }, listing);
    }

    /// <summary>Amends an offer the caller owns.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(ListingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ListingDetailDto>> Update(
        Guid id,
        [FromBody] UpdateListingRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await listings.UpdateAsync(id, request, CurrentUserId(), cancellationToken));
    }

    /// <summary>Withdraws an offer. Archives it; never deletes the row.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await listings.ArchiveAsync(id, CurrentUserId(), cancellationToken);

        return NoContent();
    }

    /// <summary>Submits a draft for moderation.</summary>
    [HttpPost("{id:guid}/submit")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(ListingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ListingDetailDto>> Submit(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await listings.TransitionAsync(
            id, ListingStatus.PendingModeration, CurrentUserId(), cancellationToken));
    }

    /// <summary>Puts an approved offer back on sale.</summary>
    [HttpPost("{id:guid}/publish")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(ListingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ListingDetailDto>> Publish(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await listings.TransitionAsync(
            id, ListingStatus.Published, CurrentUserId(), cancellationToken));
    }

    /// <summary>
    /// Takes a live offer off sale without losing its approval, so putting it back does not
    /// mean queueing for moderation again.
    /// </summary>
    [HttpPost("{id:guid}/unpublish")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(ListingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ListingDetailDto>> Unpublish(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await listings.TransitionAsync(
            id, ListingStatus.Approved, CurrentUserId(), cancellationToken));
    }

    // ---- moderation -----------------------------------------------------------------

    /// <summary>
    /// Records a moderator's decision. Approving also puts the offer on sale.
    /// </summary>
    /// <remarks>
    /// Moderator-only, and separate from catalogue administration so review can be delegated
    /// without granting write access to the shared book catalogue.
    /// </remarks>
    [HttpPost("{id:guid}/moderate")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme, Policy = MarketplacePolicies.Moderator)]
    [ProducesResponseType(typeof(ListingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ListingDetailDto>> Moderate(
        Guid id,
        [FromBody] ModerateListingRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await listings.ModerateAsync(id, request, CurrentUserId(), cancellationToken));
    }

    // ---- identity -------------------------------------------------------------------

    /// <summary>The caller's <c>AppUser.UserID</c>, from the token. Never from the request body.</summary>
    private Guid CurrentUserId() =>
        OptionalUserId() ?? throw new ForbiddenException("The access token does not identify a user.");

    private Guid? OptionalUserId()
    {
        var subject = User.FindFirst("sub")?.Value
                      ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(subject, out var userId) ? userId : null;
    }
}
