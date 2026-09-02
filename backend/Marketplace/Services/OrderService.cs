using System.Linq.Expressions;
using Marketplace.Api.Dtos;
using Marketplace.Data;
using Marketplace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Marketplace.Services;

/// <summary>Shared read-side projections for orders and payments.</summary>
public interface IOrderReader
{
    Task<IReadOnlyList<OrderSummaryDto>> SummariesForCheckoutAsync(Guid checkoutId, CancellationToken ct = default);
    Task<PaymentDto?> PaymentForCheckoutAsync(Guid checkoutId, CancellationToken ct = default);
}

/// <summary>Buyer and seller operations on placed orders.</summary>
public interface IOrderService : IOrderReader
{
    /// <summary>Orders the caller placed.</summary>
    Task<PagedResult<OrderSummaryDto>> GetForBuyerAsync(Guid buyerUserId, OrderQuery query, CancellationToken ct = default);

    /// <summary>Orders the caller must fulfil.</summary>
    Task<PagedResult<OrderSummaryDto>> GetForSellerAsync(Guid sellerUserId, OrderQuery query, CancellationToken ct = default);

    /// <summary>
    /// One order, visible only to its buyer or its seller.
    /// </summary>
    /// <exception cref="NotFoundException">No such order, or the caller is neither party.</exception>
    Task<OrderDetailDto> GetAsync(Guid publicId, Guid callerUserId, CancellationToken ct = default);

    /// <summary>
    /// Moves an order, checking the transition, the caller's role in it, and applying the
    /// inventory effect the state machine specifies.
    /// </summary>
    Task<OrderDetailDto> TransitionAsync(
        Guid publicId, OrderStatus target, Guid callerUserId, bool callerIsAdmin, string? reason,
        CancellationToken ct = default);
}

/// <inheritdoc cref="IOrderService" />
public sealed class OrderService : IOrderService
{
    private readonly MarketplaceDbContext db;
    private readonly ILogger<OrderService> logger;

    public OrderService(MarketplaceDbContext db, ILogger<OrderService> logger)
    {
        this.db = db;
        this.logger = logger;
    }

    // ---- projections --------------------------------------------------------------------

    private static readonly Expression<Func<Order, OrderSummaryDto>> SummaryProjection = o => new OrderSummaryDto
    {
        Id = o.PublicId,
        OrderNumber = o.OrderNumber,
        CheckoutId = o.CheckoutId,
        SellerId = o.SellerUserId,
        Status = o.Status,
        Subtotal = o.Subtotal,
        DeliveryFee = o.DeliveryFee,
        Total = o.Total,
        PaymentMethod = o.PaymentMethod,
        ItemCount = o.Items.Count,
        PlacedAt = o.PlacedAt,
    };

    private static readonly Expression<Func<Order, OrderDetailDto>> DetailProjection = o => new OrderDetailDto
    {
        Id = o.PublicId,
        OrderNumber = o.OrderNumber,
        CheckoutId = o.CheckoutId,
        BuyerId = o.BuyerUserId,
        SellerId = o.SellerUserId,
        Status = o.Status,
        Items = o.Items.OrderBy(i => i.OrderItemId).Select(i => new OrderItemDto
        {
            Id = i.OrderItemId,
            ListingId = i.Listing.PublicId,
            BookId = i.Listing.Book.PublicId,
            BookTitle = i.BookTitle,
            BookAuthors = i.BookAuthors,
            Condition = i.Condition,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity,
            LineTotal = i.LineTotal,
        }).ToList(),
        ShipTo = new ShippingAddressDto
        {
            RecipientName = o.ShipToName,
            PhoneNumber = o.ShipToPhone,
            AddressLine1 = o.ShipToAddressLine1,
            AddressLine2 = o.ShipToAddressLine2,
            City = o.ShipToCity,
            District = o.ShipToDistrict,
            PostalCode = o.ShipToPostalCode,
        },
        Subtotal = o.Subtotal,
        DeliveryFee = o.DeliveryFee,
        Total = o.Total,
        PaymentMethod = o.PaymentMethod,
        BuyerNotes = o.BuyerNotes,
        CancellationReason = o.CancellationReason,
        PlacedAt = o.PlacedAt,
        ConfirmedAt = o.ConfirmedAt,
        ShippedAt = o.ShippedAt,
        DeliveredAt = o.DeliveredAt,
        ClosedAt = o.ClosedAt,
        History = o.Events.OrderBy(e => e.CreatedAt).Select(e => new OrderEventDto
        {
            FromStatus = e.FromStatus,
            ToStatus = e.ToStatus,
            Actor = e.Actor,
            Reason = e.Reason,
            CreatedAt = e.CreatedAt,
        }).ToList(),
        AvailableTransitions = new List<OrderStatus>(),
    };

    // ---- reading ------------------------------------------------------------------------

    public async Task<IReadOnlyList<OrderSummaryDto>> SummariesForCheckoutAsync(
        Guid checkoutId, CancellationToken ct = default) =>
        await db.Orders.AsNoTracking()
            .Where(o => o.CheckoutId == checkoutId)
            .OrderBy(o => o.OrderId)
            .Select(SummaryProjection)
            .ToListAsync(ct);

    public async Task<PaymentDto?> PaymentForCheckoutAsync(Guid checkoutId, CancellationToken ct = default) =>
        await db.Payments.AsNoTracking()
            .Where(p => p.CheckoutId == checkoutId)
            .Select(p => new PaymentDto
            {
                Id = p.PublicId,
                Method = p.Method,
                Status = p.Status,
                Amount = p.Amount,
                Currency = p.Currency,
                InitiatedAt = p.InitiatedAt,
                CompletedAt = p.CompletedAt,
                FailureReason = p.FailureReason,
            })
            .FirstOrDefaultAsync(ct);

    public Task<PagedResult<OrderSummaryDto>> GetForBuyerAsync(
        Guid buyerUserId, OrderQuery query, CancellationToken ct = default) =>
        PageAsync(db.Orders.AsNoTracking().Where(o => o.BuyerUserId == buyerUserId), query, ct);

    public Task<PagedResult<OrderSummaryDto>> GetForSellerAsync(
        Guid sellerUserId, OrderQuery query, CancellationToken ct = default) =>
        PageAsync(db.Orders.AsNoTracking().Where(o => o.SellerUserId == sellerUserId), query, ct);

    private static async Task<PagedResult<OrderSummaryDto>> PageAsync(
        IQueryable<Order> orders, OrderQuery query, CancellationToken ct)
    {
        if (query.Status is { } status)
        {
            orders = orders.Where(o => o.Status == status);
        }

        var total = await orders.CountAsync(ct);

        if (total == 0)
        {
            return PagedResult<OrderSummaryDto>.Empty(query.Page, query.PageSize);
        }

        var items = await orders
            // Newest first, tie-broken on the key so paging is deterministic.
            .OrderByDescending(o => o.PlacedAt).ThenByDescending(o => o.OrderId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(SummaryProjection)
            .ToListAsync(ct);

        return new PagedResult<OrderSummaryDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total,
        };
    }

    public async Task<OrderDetailDto> GetAsync(Guid publicId, Guid callerUserId, CancellationToken ct = default)
    {
        var order = await db.Orders.AsNoTracking()
            .Where(o => o.PublicId == publicId)
            .Select(DetailProjection)
            .FirstOrDefaultAsync(ct);

        // Not found rather than forbidden when the caller is neither party: an order is private
        // between its buyer and its seller, and confirming one exists tells an outsider
        // something about other people's business.
        if (order is null || (order.BuyerId != callerUserId && order.SellerId != callerUserId))
        {
            throw new NotFoundException("Order", publicId);
        }

        var actor = order.BuyerId == callerUserId ? OrderActor.Buyer : OrderActor.Seller;

        return order with
        {
            AvailableTransitions = OrderStateMachine.NextStatesFor(order.Status, actor),
        };
    }

    // ---- transitions --------------------------------------------------------------------

    public async Task<OrderDetailDto> TransitionAsync(
        Guid publicId,
        OrderStatus target,
        Guid callerUserId,
        bool callerIsAdmin,
        string? reason,
        CancellationToken ct = default)
    {
        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.PublicId == publicId, ct)
            ?? throw new NotFoundException("Order", publicId);

        var actor = ResolveActor(order, callerUserId, callerIsAdmin);

        var result = OrderStateMachine.Validate(order.Status, target, actor, reason);

        if (!result.IsAllowed)
        {
            throw new ConflictException(result.Error!, "invalid_order_transition");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // The status change is itself conditional on the status we validated against. If another
        // request moved the order in between, this affects zero rows and we stop - which is what
        // makes the inventory effect below run exactly once.
        var from = order.Status;
        var now = DateTime.UtcNow;

        // The SetProperty chain has to be written inline. ExecuteUpdate accepts only a literal
        // chain of SetProperty calls - handing it a helper method leaves an untranslatable node
        // in the expression tree and the query fails at runtime, not at compile time.
        var claim = db.Orders.Where(o => o.OrderId == order.OrderId && o.Status == from);

        var affected = target switch
        {
            OrderStatus.Confirmed => await claim.ExecuteUpdateAsync(set => set
                .SetProperty(o => o.Status, target)
                .SetProperty(o => o.ConfirmedAt, now), ct),

            OrderStatus.Shipped => await claim.ExecuteUpdateAsync(set => set
                .SetProperty(o => o.Status, target)
                .SetProperty(o => o.ShippedAt, now), ct),

            OrderStatus.Delivered => await claim.ExecuteUpdateAsync(set => set
                .SetProperty(o => o.Status, target)
                .SetProperty(o => o.DeliveredAt, now)
                .SetProperty(o => o.ClosedAt, now), ct),

            OrderStatus.Cancelled or OrderStatus.Rejected or OrderStatus.Refunded =>
                await claim.ExecuteUpdateAsync(set => set
                    .SetProperty(o => o.Status, target)
                    .SetProperty(o => o.ClosedAt, now)
                    .SetProperty(o => o.CancellationReason, reason), ct),

            _ => await claim.ExecuteUpdateAsync(set => set
                .SetProperty(o => o.Status, target), ct),
        };

        if (affected == 0)
        {
            await transaction.RollbackAsync(ct);
            throw new ConflictException(
                "That order was changed by someone else. Reload and try again.",
                "order_concurrency_conflict");
        }

        await ApplyInventoryEffectAsync(order, result.Transition!.Inventory, ct);

        db.OrderEvents.Add(new OrderEvent
        {
            OrderId = order.OrderId,
            FromStatus = from,
            ToStatus = target,
            ActorUserId = callerUserId,
            Actor = actor.ToString(),
            Reason = reason,
            CreatedAt = now,
        });

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        logger.LogInformation(
            "Order {OrderNumber} moved {From} -> {To} by {Actor}", order.OrderNumber, from, target, actor);

        return await GetAsync(publicId, callerUserId, ct);
    }

    /// <summary>
    /// Which side the caller is acting as.
    /// </summary>
    /// <remarks>
    /// Admin is checked last and only for someone who is neither party, so an administrator who
    /// happens to be the buyer still acts as the buyer and is bound by the buyer's rules.
    /// </remarks>
    private static OrderActor ResolveActor(Order order, Guid callerUserId, bool callerIsAdmin)
    {
        if (order.BuyerUserId == callerUserId)
        {
            return OrderActor.Buyer;
        }

        if (order.SellerUserId == callerUserId)
        {
            return OrderActor.Seller;
        }

        if (callerIsAdmin)
        {
            return OrderActor.Admin;
        }

        throw new NotFoundException("Order", order.PublicId);
    }

    /// <summary>
    /// Applies whatever the state machine says this transition does to stock.
    /// </summary>
    /// <remarks>
    /// The release is the same conditional statement as the reservation with the sign flipped,
    /// and carries no status predicate: stock must come back even if the seller archived the
    /// listing in the meantime.
    /// </remarks>
    private async Task ApplyInventoryEffectAsync(Order order, InventoryEffect effect, CancellationToken ct)
    {
        if (effect == InventoryEffect.None)
        {
            return;
        }

        foreach (var item in order.Items.OrderBy(i => i.ListingId))
        {
            var quantity = item.Quantity;

            if (effect == InventoryEffect.Release)
            {
                await db.Listings
                    .Where(l => l.ListingId == item.ListingId)
                    .ExecuteUpdateAsync(
                        set => set.SetProperty(l => l.QuantityAvailable, l => l.QuantityAvailable + quantity), ct);
            }
            else if (effect == InventoryEffect.Commit)
            {
                // Bookkeeping only - the stock left QuantityAvailable when the order was placed.
                await db.Listings
                    .Where(l => l.ListingId == item.ListingId)
                    .ExecuteUpdateAsync(
                        set => set.SetProperty(l => l.QuantitySold, l => l.QuantitySold + quantity), ct);
            }
        }
    }
}
