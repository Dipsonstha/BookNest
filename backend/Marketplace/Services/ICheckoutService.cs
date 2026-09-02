using Marketplace.Api.Dtos;

namespace Marketplace.Services;

/// <summary>Turns a set of offers into orders, atomically.</summary>
public interface ICheckoutService
{
    /// <summary>
    /// Reserves stock, creates one order per seller and one payment for the checkout, all in a
    /// single database transaction.
    /// </summary>
    /// <param name="idempotencyKey">
    /// Client-supplied. A repeat of the same key by the same buyer replays the original result
    /// rather than buying twice. The same key from a <em>different</em> buyer is a conflict, not
    /// a match - the unique index on it is global.
    /// </param>
    /// <exception cref="Domain.NotFoundException">The address or a listing does not exist.</exception>
    /// <exception cref="Domain.ForbiddenException">The address belongs to someone else.</exception>
    /// <exception cref="Domain.ConflictException">Stock ran out, or the key belongs to another buyer.</exception>
    /// <exception cref="Domain.BusinessRuleException">A listing is not purchasable, or is the buyer's own.</exception>
    Task<CheckoutResultDto> CheckoutAsync(
        CheckoutRequest request,
        Guid buyerUserId,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}
