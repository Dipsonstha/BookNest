using Marketplace.Api;
using Marketplace.Api.Dtos;
using Marketplace.Data;
using Marketplace.Domain;
using Marketplace.Services.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Marketplace.Services;

/// <inheritdoc />
public sealed class CheckoutService : ICheckoutService
{
    private readonly MarketplaceDbContext db;
    private readonly IPaymentProviderRegistry providers;
    private readonly IOrderReader reader;
    private readonly CheckoutOptions options;
    private readonly ILogger<CheckoutService> logger;

    public CheckoutService(
        MarketplaceDbContext db,
        IPaymentProviderRegistry providers,
        IOrderReader reader,
        IOptions<MarketplaceApiOptions> options,
        ILogger<CheckoutService> logger)
    {
        this.db = db;
        this.providers = providers;
        this.reader = reader;
        this.options = options.Value.Checkout;
        this.logger = logger;
    }

    public async Task<CheckoutResultDto> CheckoutAsync(
        CheckoutRequest request,
        Guid buyerUserId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        // ---- 0. idempotency, before anything is touched --------------------------------
        var replay = await TryReplayAsync(idempotencyKey, buyerUserId, cancellationToken);
        if (replay is not null)
        {
            return replay;
        }

        if (!providers.Supports(request.PaymentMethod))
        {
            throw new PaymentProviderException(
                $"{request.PaymentMethod} is not available yet.", "payment_method_unavailable");
        }

        var requested = Consolidate(request.Items);
        var checkoutId = Guid.NewGuid();

        // ---- the transaction ------------------------------------------------------------
        // Everything below either commits together or not at all. No external call happens
        // inside it: a provider is another company's server, and holding row locks on reserved
        // listings across that call would block every other buyer of those books.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var address = await RequireOwnedAddressAsync(request.AddressId, buyerUserId, cancellationToken);
        var listings = await LoadAndValidateAsync(requested, buyerUserId, cancellationToken);

        // ---- reserve ---------------------------------------------------------------------
        // Ordered by ListingId so two buyers with overlapping carts always take row locks in
        // the same sequence. Without that ordering they can each hold one and wait for the
        // other, and the pair deadlocks.
        foreach (var listingId in requested.Keys.OrderBy(id => listings[id].ListingId))
        {
            var listing = listings[listingId];
            var quantity = requested[listingId];

            await ReserveAsync(listing, quantity, cancellationToken);
        }

        // ---- one order per seller --------------------------------------------------------
        var orders = new List<Order>();
        var now = DateTime.UtcNow;

        foreach (var group in requested
                     .GroupBy(item => listings[item.Key].SellerUserId)
                     .OrderBy(g => g.Key))
        {
            var order = BuildOrder(group.Key, buyerUserId, checkoutId, address, request, now);

            foreach (var (listingPublicId, quantity) in group)
            {
                var listing = listings[listingPublicId];
                order.Items.Add(BuildOrderItem(listing, quantity));
            }

            // Server-computed, from the prices just read out of the database. The request
            // carries no amounts at all, so there is nothing to disagree with.
            order.Subtotal = order.Items.Sum(i => i.LineTotal);
            order.DeliveryFee = options.DeliveryFeePerOrder;
            order.Total = order.Subtotal + order.DeliveryFee;

            order.Events.Add(new OrderEvent
            {
                FromStatus = OrderStatus.Pending,
                ToStatus = OrderStatus.Pending,
                ActorUserId = buyerUserId,
                Actor = OrderActor.Buyer.ToString(),
                Reason = "Order placed.",
                CreatedAt = now,
            });

            orders.Add(order);
            db.Orders.Add(order);
        }

        // ---- one payment for the whole checkout ------------------------------------------
        var provider = providers.For(request.PaymentMethod);

        var payment = new Payment
        {
            PublicId = Guid.NewGuid(),
            CheckoutId = checkoutId,
            BuyerUserId = buyerUserId,
            Method = request.PaymentMethod,
            Status = PaymentStatus.Pending,
            Provider = provider.Key,
            Amount = orders.Sum(o => o.Total),
            Currency = "NPR",
            IdempotencyKey = idempotencyKey,
            CreatedAt = now,
        };

        db.Payments.Add(payment);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsDuplicateIdempotencyKey(ex))
        {
            // Two requests with the same key raced past the replay check. The unique index is
            // the arbiter; this one loses and replays the winner's result.
            await transaction.RollbackAsync(cancellationToken);

            return await TryReplayAsync(idempotencyKey, buyerUserId, cancellationToken)
                   ?? throw new ConflictException(
                       "That checkout is already being processed.", "checkout_in_progress");
        }

        logger.LogInformation(
            "Checkout {CheckoutId} created {OrderCount} order(s) for buyer {BuyerId}, total {Total}",
            checkoutId, orders.Count, buyerUserId, payment.Amount);

        // ---- outside the transaction ------------------------------------------------------
        var initiation = await InitiateAsync(payment, provider, cancellationToken);

        return await BuildResultAsync(checkoutId, initiation?.RedirectUrl, replayed: false, cancellationToken);
    }

    // ---- idempotency --------------------------------------------------------------------

    /// <summary>
    /// Returns the earlier result for this key, or null if there is none.
    /// </summary>
    /// <remarks>
    /// <b>The buyer is part of the lookup, not just the key.</b> <c>UX_MktPayment_Idempotency</c>
    /// spans the whole table, so a key matched on its own could hand one buyer another buyer's
    /// orders. A key already used by someone else is a conflict, never a match.
    /// </remarks>
    private async Task<CheckoutResultDto?> TryReplayAsync(
        string idempotencyKey, Guid buyerUserId, CancellationToken cancellationToken)
    {
        var existing = await db.Payments
            .AsNoTracking()
            .Where(p => p.IdempotencyKey == idempotencyKey)
            .Select(p => new { p.CheckoutId, p.BuyerUserId })
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is null)
        {
            return null;
        }

        if (existing.BuyerUserId != buyerUserId)
        {
            logger.LogWarning(
                "Idempotency key reuse across buyers rejected. Key belongs to {Owner}, presented by {Presenter}",
                existing.BuyerUserId, buyerUserId);

            throw new ConflictException(
                "That idempotency key has already been used. Use a new one.",
                "idempotency_key_conflict");
        }

        return await BuildResultAsync(existing.CheckoutId, null, replayed: true, cancellationToken);
    }

    private static bool IsDuplicateIdempotencyKey(DbUpdateException ex) =>
        ex.InnerException?.Message.Contains("UX_MktPayment_Idempotency", StringComparison.OrdinalIgnoreCase) == true;

    // ---- validation ---------------------------------------------------------------------

    private static Dictionary<Guid, int> Consolidate(IReadOnlyList<CheckoutItemRequest> items)
    {
        var consolidated = new Dictionary<Guid, int>();

        foreach (var item in items)
        {
            // The same listing twice is one line with the quantities added, not two
            // reservations - which would also violate the ordered-locking rule.
            consolidated[item.ListingId] = consolidated.GetValueOrDefault(item.ListingId) + item.Quantity;
        }

        return consolidated;
    }

    private async Task<Address> RequireOwnedAddressAsync(
        long addressId, Guid buyerUserId, CancellationToken cancellationToken)
    {
        var address = await db.Addresses
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AddressId == addressId && a.DeletedAt == null, cancellationToken)
            ?? throw new NotFoundException("Address", addressId);

        if (address.UserId != buyerUserId)
        {
            // Otherwise a caller could post an order to somebody else's saved address by id.
            throw new ForbiddenException("That delivery address belongs to another user.");
        }

        return address;
    }

    private async Task<Dictionary<Guid, Listing>> LoadAndValidateAsync(
        Dictionary<Guid, int> requested, Guid buyerUserId, CancellationToken cancellationToken)
    {
        if (requested.Count == 0)
        {
            throw new BusinessRuleException("A checkout needs at least one item.", "empty_checkout");
        }

        if (requested.Count > options.MaxItemsPerCheckout)
        {
            throw new BusinessRuleException(
                $"A checkout may contain at most {options.MaxItemsPerCheckout} distinct listings.",
                "too_many_items");
        }

        var ids = requested.Keys.ToList();

        var listings = await db.Listings
            .AsNoTracking()
            .Include(l => l.Book)
                .ThenInclude(b => b.Authors)
                    .ThenInclude(ba => ba.Author)
            .Where(l => ids.Contains(l.PublicId))
            .ToDictionaryAsync(l => l.PublicId, cancellationToken);

        foreach (var (publicId, quantity) in requested)
        {
            if (!listings.TryGetValue(publicId, out var listing))
            {
                throw new NotFoundException("Listing", publicId);
            }

            if (quantity > options.MaxQuantityPerItem)
            {
                throw new BusinessRuleException(
                    $"At most {options.MaxQuantityPerItem} copies of one listing per order.",
                    "quantity_limit_exceeded");
            }

            if (listing.SellerUserId == buyerUserId)
            {
                // CK_MktOrder_NotSelfPurchase would also catch this, but as a constraint
                // violation surfacing as a 500. Refuse it here with something readable.
                throw new BusinessRuleException(
                    $"'{listing.Book.Title}' is your own listing.",
                    "cannot_buy_own_listing");
            }

            if (listing.Status != ListingStatus.Published || listing.DeletedAt is not null)
            {
                // Named, because a cart can sit for days and the seller may have withdrawn it.
                throw new BusinessRuleException(
                    $"'{listing.Book.Title}' is no longer available.",
                    "listing_not_purchasable");
            }
        }

        return listings;
    }

    // ---- the reservation -----------------------------------------------------------------

    /// <summary>
    /// Takes stock with one conditional statement.
    /// </summary>
    /// <remarks>
    /// <para>The <c>WHERE</c> clause is the business rule, so there is no window between
    /// checking and taking. SQL Server holds an exclusive lock on the row for the statement's
    /// duration, which serialises concurrent buyers; the loser matches zero rows because the
    /// quantity predicate is no longer true.</para>
    /// <para>Deliberately not a read followed by a write. Reading the quantity and then
    /// subtracting from the value read is the classic lost-update bug, and no amount of
    /// application-level care fixes it - two readers can both see 1.</para>
    /// </remarks>
    private async Task ReserveAsync(Listing listing, int quantity, CancellationToken cancellationToken)
    {
        var affected = await db.Listings
            .Where(l => l.ListingId == listing.ListingId
                        && l.Status == ListingStatus.Published
                        && l.DeletedAt == null
                        && l.QuantityAvailable >= quantity)
            .ExecuteUpdateAsync(
                set => set.SetProperty(l => l.QuantityAvailable, l => l.QuantityAvailable - quantity),
                cancellationToken);

        if (affected == 0)
        {
            // Someone else took the last copy, or the seller withdrew it, between validation and
            // here. The transaction rolls back on the way out, so nothing partial survives.
            throw new ConflictException(
                $"'{listing.Book.Title}' no longer has {quantity} " +
                $"cop{(quantity == 1 ? "y" : "ies")} available.",
                "insufficient_stock");
        }
    }

    // ---- building ------------------------------------------------------------------------

    private static Order BuildOrder(
        Guid sellerUserId,
        Guid buyerUserId,
        Guid checkoutId,
        Address address,
        CheckoutRequest request,
        DateTime now) => new()
        {
            PublicId = Guid.NewGuid(),
            OrderNumber = GenerateOrderNumber(now),
            CheckoutId = checkoutId,
            BuyerUserId = buyerUserId,
            SellerUserId = sellerUserId,
            Status = OrderStatus.Pending,
            PaymentMethod = request.PaymentMethod,
            BuyerNotes = string.IsNullOrWhiteSpace(request.BuyerNotes) ? null : request.BuyerNotes.Trim(),
            PlacedAt = now,

            // Copied, not referenced. MktAddress has UpdatedAt and DeletedAt, so a foreign key
            // would let a later edit rewrite where a delivered order was actually sent.
            ShipToName = address.RecipientName,
            ShipToPhone = address.PhoneNumber,
            ShipToAddressLine1 = address.AddressLine1,
            ShipToAddressLine2 = address.AddressLine2,
            ShipToCity = address.City,
            ShipToDistrict = address.District,
            ShipToPostalCode = address.PostalCode,
        };

    private static OrderItem BuildOrderItem(Listing listing, int quantity)
    {
        // Read from the listing on the server. The request carries no price.
        var unitPrice = listing.Price;

        return new OrderItem
        {
            ListingId = listing.ListingId,
            BookId = listing.BookId,

            // Snapshots. The book may be renamed and the listing archived; the order still reads
            // correctly years later.
            BookTitle = listing.Book.Title,
            BookAuthors = FormatAuthors(listing),
            Condition = listing.Condition,

            UnitPrice = unitPrice,
            Quantity = quantity,
            LineTotal = unitPrice * quantity,
        };
    }

    private static string? FormatAuthors(Listing listing)
    {
        var names = listing.Book.Authors
            .OrderBy(ba => ba.Ordinal)
            .Select(ba => ba.Author.Name)
            .ToList();

        if (names.Count == 0)
        {
            return null;
        }

        var joined = string.Join(", ", names);
        return joined.Length <= 600 ? joined : joined[..600];
    }

    /// <summary>
    /// A human-quotable reference, unique without a counter.
    /// </summary>
    /// <remarks>
    /// <c>UX_MktOrder_OrderNumber</c> demands uniqueness at insert, before an identity value
    /// exists. A sequence would serialise every checkout on one row; eight hex characters from a
    /// fresh GUID collide with vanishing probability and need no coordination.
    /// </remarks>
    private static string GenerateOrderNumber(DateTime now) =>
        $"BN-{now:yyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

    // ---- payment initiation, after the commit ---------------------------------------------

    private async Task<PaymentInitiation?> InitiateAsync(
        Payment payment, IPaymentProvider provider, CancellationToken cancellationToken)
    {
        try
        {
            var initiation = await provider.InitiateAsync(payment, cancellationToken);

            if (!initiation.RequiresRedirect)
            {
                // Cash on delivery: nothing to begin, the payment waits for the parcel.
                return initiation;
            }

            var transition = PaymentStateMachine.Validate(
                payment.Status, PaymentStatus.Initiated, hasProviderConfirmation: false, reason: null);

            if (transition.IsAllowed)
            {
                await db.Payments
                    .Where(p => p.PaymentId == payment.PaymentId && p.Status == PaymentStatus.Pending)
                    .ExecuteUpdateAsync(set => set
                        .SetProperty(p => p.Status, PaymentStatus.Initiated)
                        .SetProperty(p => p.InitiatedAt, DateTime.UtcNow)
                        .SetProperty(p => p.ProviderReference, initiation.ProviderReference),
                        cancellationToken);
            }

            return initiation;
        }
        catch (Exception ex) when (ex is not MarketplaceException)
        {
            // The orders exist and the stock is held. Rather than unwinding a committed
            // transaction, the payment is marked failed and the expiry sweep releases the stock
            // on the normal path - the same route an abandoned checkout takes.
            logger.LogError(ex, "Payment initiation failed for checkout {CheckoutId}", payment.CheckoutId);

            await db.Payments
                .Where(p => p.PaymentId == payment.PaymentId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(p => p.Status, PaymentStatus.Failed)
                    .SetProperty(p => p.FailureReason, "Could not reach the payment provider."),
                    cancellationToken);

            throw new PaymentProviderException(
                "The payment provider could not be reached. The order was not confirmed and will " +
                "be released shortly; no money has been taken.",
                "payment_initiation_failed");
        }
    }

    private async Task<CheckoutResultDto> BuildResultAsync(
        Guid checkoutId, string? redirectUrl, bool replayed, CancellationToken cancellationToken)
    {
        var orders = await reader.SummariesForCheckoutAsync(checkoutId, cancellationToken);
        var payment = await reader.PaymentForCheckoutAsync(checkoutId, cancellationToken)
                      ?? throw new InvalidOperationException($"Checkout {checkoutId} has no payment.");

        return new CheckoutResultDto
        {
            CheckoutId = checkoutId,
            Orders = orders,
            Payment = payment,
            GrandTotal = orders.Sum(o => o.Total),
            RedirectUrl = redirectUrl,
            WasReplayed = replayed,
        };
    }
}
