using Marketplace.Api;
using Marketplace.Data;
using Marketplace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Marketplace.Services;

/// <summary>What one sweep did.</summary>
public sealed record ExpirySweepResult(int OrdersExpired, int ListingsRestocked);

/// <summary>
/// Releases stock held by orders that were never going to complete.
/// </summary>
/// <remarks>
/// A plain service, callable from a test, a scheduled job or an admin endpoint. No background-job
/// framework is introduced for it.
/// </remarks>
public interface IOrderExpiryService
{
    /// <summary>
    /// Cancels pending orders past their window and returns their stock.
    /// </summary>
    /// <remarks>
    /// Safe to run repeatedly and concurrently: each order is claimed by a conditional update on
    /// its status, so a second sweep finds nothing to do and no stock is returned twice.
    /// </remarks>
    Task<ExpirySweepResult> SweepAsync(DateTime? asOf = null, CancellationToken ct = default);
}

/// <inheritdoc />
public sealed class OrderExpiryService : IOrderExpiryService
{
    private readonly MarketplaceDbContext db;
    private readonly CheckoutOptions options;
    private readonly ILogger<OrderExpiryService> logger;

    public OrderExpiryService(
        MarketplaceDbContext db,
        IOptions<MarketplaceApiOptions> options,
        ILogger<OrderExpiryService> logger)
    {
        this.db = db;
        this.options = options.Value.Checkout;
        this.logger = logger;
    }

    public async Task<ExpirySweepResult> SweepAsync(DateTime? asOf = null, CancellationToken ct = default)
    {
        var now = asOf ?? DateTime.UtcNow;

        // Two windows, because the two situations are different. An online order still Pending
        // is a buyer who closed the tab at the provider; a cash order still Pending is a seller
        // who has not opened their dashboard. Cancelling the second on the first's timetable
        // would kill legitimate business within the hour.
        var onlineCutoff = now.AddMinutes(-options.OnlineUnpaidExpiryMinutes);
        var cashCutoff = now.AddDays(-options.CashPendingExpiryDays);

        // Index seek: IX_MktOrder_StatusPlaced is exactly (Status, PlacedAt).
        var candidates = await db.Orders
            .AsNoTracking()
            .Where(o => o.Status == OrderStatus.Pending
                        && ((o.PaymentMethod != PaymentMethod.CashOnDelivery && o.PlacedAt < onlineCutoff)
                            || (o.PaymentMethod == PaymentMethod.CashOnDelivery && o.PlacedAt < cashCutoff)))
            .Select(o => new { o.OrderId, o.PublicId, o.OrderNumber, o.PaymentMethod })
            .ToListAsync(ct);

        var expired = 0;
        var restocked = 0;

        foreach (var candidate in candidates)
        {
            var released = await ExpireOneAsync(candidate.OrderId, now, ct);

            if (released is null)
            {
                // Claimed by another sweep, or the buyer completed or cancelled it in between.
                continue;
            }

            expired++;
            restocked += released.Value;

            logger.LogInformation(
                "Expired order {OrderNumber} ({Method}) and released {Lines} line(s) of stock",
                candidate.OrderNumber, candidate.PaymentMethod, released.Value);
        }

        return new ExpirySweepResult(expired, restocked);
    }

    /// <summary>
    /// Expires one order, or returns null if someone else already handled it.
    /// </summary>
    /// <remarks>
    /// <para>The idempotency is in the first statement. Claiming the order is
    /// <c>UPDATE ... WHERE OrderId = @id AND Status = Pending</c>; exactly one caller can match,
    /// and the stock is only returned by the caller that did. A second sweep - or a second
    /// application instance running the same sweep - affects zero rows and returns without
    /// touching inventory.</para>
    /// <para>Both statements are in one transaction, so an order can never be marked cancelled
    /// without its stock coming back.</para>
    /// </remarks>
    private async Task<int?> ExpireOneAsync(long orderId, DateTime now, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var claimed = await db.Orders
            .Where(o => o.OrderId == orderId && o.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(set => set
                .SetProperty(o => o.Status, OrderStatus.Cancelled)
                .SetProperty(o => o.ClosedAt, now)
                .SetProperty(o => o.CancellationReason, "Expired before payment was completed."),
                ct);

        if (claimed == 0)
        {
            await transaction.RollbackAsync(ct);
            return null;
        }

        var items = await db.OrderItems
            .AsNoTracking()
            .Where(i => i.OrderId == orderId)
            .Select(i => new { i.ListingId, i.Quantity })
            .OrderBy(i => i.ListingId)
            .ToListAsync(ct);

        foreach (var item in items)
        {
            var quantity = item.Quantity;

            // No status predicate: the stock comes back even if the seller archived the listing
            // while the order was pending.
            await db.Listings
                .Where(l => l.ListingId == item.ListingId)
                .ExecuteUpdateAsync(
                    set => set.SetProperty(l => l.QuantityAvailable, l => l.QuantityAvailable + quantity), ct);
        }

        db.OrderEvents.Add(new OrderEvent
        {
            OrderId = orderId,
            FromStatus = OrderStatus.Pending,
            ToStatus = OrderStatus.Cancelled,
            ActorUserId = null,
            Actor = OrderActor.System.ToString(),
            Reason = "Expired before payment was completed.",
            CreatedAt = now,
        });

        // The payment for this checkout is cancelled too, unless it already succeeded - which it
        // cannot have, since the order was still Pending.
        var order = await db.Orders.AsNoTracking()
            .Where(o => o.OrderId == orderId)
            .Select(o => new { o.CheckoutId })
            .FirstAsync(ct);

        await db.Payments
            .Where(p => p.CheckoutId == order.CheckoutId
                        && (p.Status == PaymentStatus.Pending || p.Status == PaymentStatus.Initiated))
            .ExecuteUpdateAsync(set => set
                .SetProperty(p => p.Status, PaymentStatus.Cancelled)
                .SetProperty(p => p.FailureReason, "Checkout expired before payment was completed."),
                ct);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return items.Count;
    }
}
