using Marketplace.Api.Dtos;
using Marketplace.Domain;

namespace Marketplace.Services;

/// <summary>
/// Seller offers against catalogue books.
/// </summary>
/// <remarks>
/// Every method that touches an existing listing takes the acting user's id and checks it
/// against <c>MktListing.SellerUserId</c>. Ownership is never inferred from a role: BookNest is
/// consumer to consumer, so "is a seller" is true of everyone and proves nothing. The only
/// question that matters is "is this one yours".
/// </remarks>
public interface IListingService
{
    /// <summary>Public browse. Returns only offers a buyer can actually see.</summary>
    Task<PagedResult<ListingSummaryDto>> SearchAsync(
        ListingQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// One offer. <paramref name="callerUserId"/> widens visibility to the owner's own
    /// non-public listings and adds the owner-only fields; anonymous callers pass null.
    /// </summary>
    Task<ListingDetailDto?> GetAsync(
        Guid publicId, Guid? callerUserId, CancellationToken cancellationToken = default);

    /// <summary>A seller's own listings, in every status.</summary>
    Task<PagedResult<ListingDetailDto>> GetMineAsync(
        Guid sellerUserId, MyListingQuery query, CancellationToken cancellationToken = default);

    /// <summary>Creates a Draft offer owned by <paramref name="sellerUserId"/>.</summary>
    /// <exception cref="NotFoundException">The book does not exist or has been deleted.</exception>
    /// <exception cref="BusinessRuleException">The request violates an offer rule.</exception>
    Task<ListingDetailDto> CreateAsync(
        CreateListingRequest request, Guid sellerUserId, CancellationToken cancellationToken = default);

    /// <summary>Amends an offer the caller owns.</summary>
    /// <exception cref="NotFoundException">No such listing.</exception>
    /// <exception cref="ForbiddenException">The caller does not own it.</exception>
    /// <exception cref="ConflictException">Its status forbids editing, or it changed concurrently.</exception>
    Task<ListingDetailDto> UpdateAsync(
        Guid publicId, UpdateListingRequest request, Guid sellerUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Withdraws an offer, moving it to Archived.
    /// </summary>
    /// <remarks>
    /// Never a row deletion. <c>MktOrderItem</c> references <c>MktListing</c> with
    /// <c>ON DELETE NO ACTION</c>, so a sold listing physically cannot be removed - and should
    /// not be, because an order must still resolve what was bought.
    /// </remarks>
    Task ArchiveAsync(Guid publicId, Guid sellerUserId, CancellationToken cancellationToken = default);

    /// <summary>Moves an offer through its lifecycle: submit, publish, take off sale.</summary>
    Task<ListingDetailDto> TransitionAsync(
        Guid publicId, ListingStatus target, Guid actingUserId, CancellationToken cancellationToken = default);

    /// <summary>Records a moderator's decision and applies the resulting status.</summary>
    Task<ListingDetailDto> ModerateAsync(
        Guid publicId, ModerateListingRequest request, Guid moderatorUserId, CancellationToken cancellationToken = default);
}
