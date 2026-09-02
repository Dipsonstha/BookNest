using System.Security.Claims;
using Marketplace.Api.Dtos;
using Marketplace.Domain;
using Marketplace.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>
/// Checkout, and the orders it produces.
/// </summary>
/// <remarks>
/// <para><b>Everything financial is server-controlled.</b> No request here carries a price, a
/// subtotal, a delivery fee, a total, a line total, a buyer, a seller, a status or a timestamp —
/// the DTOs have no such properties, so there is nothing for a client to send and nothing to
/// ignore. Prices are read from the listing at checkout; totals are computed; the buyer comes
/// from the token.</para>
///
/// <para><b>Status is never set directly.</b> Each move is a named operation whose legality,
/// permitted actor and inventory effect come from <c>OrderStateMachine</c>. There is no endpoint
/// that accepts a status.</para>
///
/// <para>An order is private between its buyer and its seller. A caller who is neither receives
/// 404 rather than 403, because confirming an order exists would tell an outsider something
/// about other people's business.</para>
/// </remarks>
[ApiController]
[Route("api")]
public sealed class OrdersController : ControllerBase
{
    private readonly ICheckoutService checkout;
    private readonly IOrderService orders;

    public OrdersController(ICheckoutService checkout, IOrderService orders)
    {
        this.checkout = checkout;
        this.orders = orders;
    }

    // ---- checkout ---------------------------------------------------------------------

    /// <summary>
    /// Buys. Reserves stock, creates one order per seller and one payment, in one transaction.
    /// </summary>
    /// <param name="idempotencyKey">
    /// Required. A repeat of the same key by the same buyer replays the original result instead
    /// of buying twice; the same key from a different buyer is rejected as a conflict.
    /// </param>
    [HttpPost("checkout")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(CheckoutResultDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CheckoutResultDto>> Checkout(
        [FromBody] CheckoutRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new BusinessRuleException(
                "An Idempotency-Key header is required so a retried checkout cannot buy twice.",
                "idempotency_key_required");
        }

        if (idempotencyKey.Length > 100)
        {
            throw new BusinessRuleException(
                "Idempotency-Key must be 100 characters or fewer.", "idempotency_key_too_long");
        }

        var result = await checkout.CheckoutAsync(
            request, CurrentUserId(), idempotencyKey.Trim(), cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    // ---- buyer ------------------------------------------------------------------------

    /// <summary>Orders the caller placed.</summary>
    [HttpGet("orders")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(PagedResult<OrderSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OrderSummaryDto>>> MyOrders(
        [FromQuery] OrderQuery query, CancellationToken cancellationToken) =>
        Ok(await orders.GetForBuyerAsync(CurrentUserId(), query, cancellationToken));

    /// <summary>One order. Visible to its buyer and its seller only.</summary>
    [HttpGet("orders/{id:guid}")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await orders.GetAsync(id, CurrentUserId(), cancellationToken));

    /// <summary>Calls off an order. Allowed until the seller starts preparing it.</summary>
    [HttpPost("orders/{id:guid}/cancel")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderDetailDto>> Cancel(
        Guid id, [FromBody] OrderTransitionRequest request, CancellationToken cancellationToken) =>
        Ok(await Transition(id, OrderStatus.Cancelled, request.Reason, cancellationToken));

    // ---- seller -----------------------------------------------------------------------

    /// <summary>Orders the caller must fulfil.</summary>
    [HttpGet("seller/orders")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(PagedResult<OrderSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OrderSummaryDto>>> SellerOrders(
        [FromQuery] OrderQuery query, CancellationToken cancellationToken) =>
        Ok(await orders.GetForSellerAsync(CurrentUserId(), query, cancellationToken));

    /// <summary>Accepts an order. For cash on delivery this is what commits the sale.</summary>
    [HttpPost("seller/orders/{id:guid}/confirm")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderDetailDto>> Confirm(Guid id, CancellationToken cancellationToken) =>
        Ok(await Transition(id, OrderStatus.Confirmed, null, cancellationToken));

    /// <summary>Declines an order. Releases the stock.</summary>
    [HttpPost("seller/orders/{id:guid}/reject")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderDetailDto>> Reject(
        Guid id, [FromBody] OrderTransitionRequest request, CancellationToken cancellationToken) =>
        Ok(await Transition(id, OrderStatus.Rejected, request.Reason, cancellationToken));

    /// <summary>Marks the order as being prepared.</summary>
    [HttpPost("seller/orders/{id:guid}/process")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderDetailDto>> Process(Guid id, CancellationToken cancellationToken) =>
        Ok(await Transition(id, OrderStatus.Processing, null, cancellationToken));

    /// <summary>Marks the order dispatched.</summary>
    [HttpPost("seller/orders/{id:guid}/ship")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderDetailDto>> Ship(Guid id, CancellationToken cancellationToken) =>
        Ok(await Transition(id, OrderStatus.Shipped, null, cancellationToken));

    /// <summary>
    /// Marks the order delivered. This is what commits the sold quantity, and for cash on
    /// delivery it is also the confirmation that the money was collected.
    /// </summary>
    [HttpPost("seller/orders/{id:guid}/deliver")]
    [Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
    [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderDetailDto>> Deliver(Guid id, CancellationToken cancellationToken) =>
        Ok(await Transition(id, OrderStatus.Delivered, null, cancellationToken));

    // ---- helpers ----------------------------------------------------------------------

    private Task<OrderDetailDto> Transition(
        Guid id, OrderStatus target, string? reason, CancellationToken cancellationToken) =>
        orders.TransitionAsync(id, target, CurrentUserId(), CallerIsAdmin(), reason, cancellationToken);

    /// <summary>The caller's <c>AppUser.UserID</c>, from the token. Never from the body.</summary>
    private Guid CurrentUserId()
    {
        var subject = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(subject, out var userId)
            ? userId
            : throw new ForbiddenException("The access token does not identify a user.");
    }

    /// <summary>
    /// Whether the caller holds an administrative role.
    /// </summary>
    /// <remarks>
    /// Only consulted for someone who is neither the buyer nor the seller, and only to permit the
    /// admin-only refund. An administrator who is themselves the buyer still acts as the buyer.
    /// </remarks>
    private bool CallerIsAdmin() => MarketplacePolicies.AdminRoles.Any(User.IsInRole);
}
