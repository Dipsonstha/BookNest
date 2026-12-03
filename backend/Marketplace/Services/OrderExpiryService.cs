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
/// A plain service. <see cref="OrderExpiryWorker"/> calls it on a timer in the running
/// application, and the tests call it directly; no background-job framework is involved.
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
    private const string ExpiryReason = "Expired before payment was completed.";
    private const string PaymentFailureReason = "Checkout expired before payment was completed.";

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

    /// <summary>One reserved line to give back.</summary>
    private sealed record ReservedLine(long ListingId, int Quantity);

    public async Task<ExpirySweepResult> SweepAsync(DateTime? asOf = null, CancellationToken ct = default)
    {
        var now = asOf ?? DateTime.UtcNow;

        // Two windows, because the two situations are different. An online order still Pending
        // is a buyer who closed the tab at the provider; a cash order still Pending is a seller
        // who has not opened their dashboard. Cancelling the second on the first's timetable
        // would kill legitimate business within the hour.
        var onlineCutoff = now.AddMinutes(-options.OnlineUnpaidExpiryMinutes);
        var cashCutoff = now.AddDays(-options.CashPendingExpiryDays);

        var batchSize = options.ExpirySweepBatchSize > 0 ? options.ExpirySweepBatchSize : 200;

        // Index seek: IX_MktOrder_StatusPlaced is exactly (Status, PlacedAt). Oldest first, and
        // capped, so a backlog drains over several sweeps rather than one enormous one.
        var candidates = await db.Orders
            .AsNoTracking()
            .Where(o => o.Status == OrderStatus.Pending
                        && ((o.PaymentMethod != PaymentMethod.CashOnDelivery && o.PlacedAt < onlineCutoff)
                            || (o.PaymentMethod == PaymentMethod.CashOnDelivery && o.PlacedAt < cashCutoff)))
            .OrderBy(o => o.PlacedAt)
            .Take(batchSize)
            .Select(o => new { o.OrderId, o.OrderNumber, o.PaymentMethod })
            .ToListAsync(ct);

        var expired = 0;
        var restocked = 0;

        foreach (var candidate in candidates)
        {
            ct.ThrowIfCancellationRequested();

            try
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
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // One bad order must not cost the rest of the batch. The order keeps its Pending
                // status, so the next sweep tries it again.
                logger.LogError(
                    ex,
                    "Failed to expire order {OrderNumber}; continuing with the rest of the sweep",
                    candidate.OrderNumber);

                // A failed attempt can leave that order's OrderEvent sitting in the change
                // tracker. Without this it would be written on the next order's save.
                db.ChangeTracker.Clear();
            }
        }

        return new ExpirySweepResult(expired, restocked);
    }

    /// <summary>
    /// Expires one order, or returns null if someone else already handled it.
    /// </summary>
    /// <remarks>
    /// <para>The idempotency is in the claim. It is
    /// <c>UPDATE ... WHERE OrderId = @id AND Status = Pending</c>; exactly one caller can match,
    /// and the stock is only returned by the caller that did. A second sweep - or a second
    /// application instance running the same sweep - affects zero rows and returns without
    /// touching inventory.</para>
    /// <para>Everything is in one transaction, so an order can never be marked cancelled
    /// without its stock coming back.</para>
    /// </remarks>
    private async Task<int?> ExpireOneAsync(long orderId, DateTime now, CancellationToken ct)
    {
        // The transition is declared, not assumed. OrderStateMachine owns both the permission
        // and the inventory consequence, exactly as it does for every transition OrderService
        // performs, so expiry cannot drift away from the rules the rest of the system obeys.
        var validation = OrderStateMachine.Validate(
            OrderStatus.Pending, OrderStatus.Cancelled, OrderActor.System, ExpiryReason);

        if (!validation.IsAllowed)
        {
            throw new InvalidOperationException(
                $"The expiry sweep may not cancel a pending order: {validation.Error}");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var claimed = await db.Orders
            .Where(o => o.OrderId == orderId && o.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(set => set
                .SetProperty(o => o.Status, OrderStatus.Cancelled)
                .SetProperty(o => o.ClosedAt, now)
                .SetProperty(o => o.CancellationReason, ExpiryReason),
                ct);

        if (claimed == 0)
        {
            await transaction.RollbackAsync(ct);
            return null;
        }

        // Ordered by ListingId, matching the sequence checkout takes its row locks in, so a
        // sweep and a concurrent checkout cannot each hold one listing and wait for the other.
        var lines = (await db.OrderItems
                .AsNoTracking()
                .Where(i => i.OrderId == orderId)
                .Select(i => new { i.ListingId, i.Quantity })
                .OrderBy(i => i.ListingId)
                .ToListAsync(ct))
            .Select(i => new ReservedLine(i.ListingId, i.Quantity))
            .ToList();

        await ApplyInventoryEffectAsync(lines, validation.Transition!.Inventory, ct);

        db.OrderEvents.Add(new OrderEvent
        {
            OrderId = orderId,
            FromStatus = OrderStatus.Pending,
            ToStatus = OrderStatus.Cancelled,
            ActorUserId = null,
            Actor = OrderActor.System.ToString(),
            Reason = ExpiryReason,
            CreatedAt = now,
        });

        await CancelPaymentIfWholeCheckoutIsOverAsync(orderId, ct);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return lines.Count;
    }

    /// <summary>
    /// Applies the inventory consequence the state machine declared for this transition.
    /// </summary>
    private async Task ApplyInventoryEffectAsync(
        IReadOnlyList<ReservedLine> lines, InventoryEffect effect, CancellationToken ct)
    {
        if (effect != InventoryEffect.Release)
        {
            return;
        }

        foreach (var line in lines)
        {
            var quantity = line.Quantity;

            // No status predicate: the stock comes back even if the seller archived the listing
            // while the order was pending.
            await db.Listings
                .Where(l => l.ListingId == line.ListingId)
                .ExecuteUpdateAsync(
                    set => set.SetProperty(l => l.QuantityAvailable, l => l.QuantityAvailable + quantity), ct);
        }
    }

    /// <summary>
    /// Cancels the checkout's payment, but only once no order from that checkout is still alive.
    /// </summary>
    /// <remarks>
    /// <para>A payment covers every order a checkout produced - one per seller - so it is not
    /// any single order's to cancel. If a two-seller checkout has one order confirmed and the
    /// other expiring, cancelling the shared payment would leave the confirmed order permanently
    /// unpayable, because <see cref="PaymentStatus.Cancelled"/> is terminal in
    /// <see cref="PaymentStateMachine"/>.</para>
    /// <para>The current order has already been claimed as Cancelled inside this transaction, so
    /// it counts as finished when the sibling check runs.</para>
    /// </remarks>
    private async Task CancelPaymentIfWholeCheckoutIsOverAsync(long orderId, CancellationToken ct)
    {
        var checkoutId = await db.Orders
            .AsNoTracking()
            .Where(o => o.OrderId == orderId)
            .Select(o => o.CheckoutId)
            .FirstAsync(ct);

        // "Finished" is the state machine's own definition, not a second copy of it here.
        var finished = OrderStateMachine.Terminal.ToArray();

        var siblingStillActive = await db.Orders
            .AsNoTracking()
            .AnyAsync(o => o.CheckoutId == checkoutId
                           && o.OrderId != orderId
                           && !finished.Contains(o.Status),
                ct);

        if (siblingStillActive)
        {
            logger.LogInformation(
                "Left the payment for checkout {CheckoutId} alone: another order from it is still active",
                checkoutId);
            return;
        }

        await db.Payments
            .Where(p => p.CheckoutId == checkoutId
                        && (p.Status == PaymentStatus.Pending || p.Status == PaymentStatus.Initiated))
            .ExecuteUpdateAsync(set => set
                .SetProperty(p => p.Status, PaymentStatus.Cancelled)
                .SetProperty(p => p.FailureReason, PaymentFailureReason),
                ct);
    }
}
