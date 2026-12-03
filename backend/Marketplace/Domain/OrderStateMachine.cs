namespace Marketplace.Domain;

/// <summary>Who is attempting a state change. Transitions are permitted per actor.</summary>
public enum OrderActor : byte
{
    Buyer = 1,
    Seller = 2,
    Admin = 3,

    /// <summary>The application itself, e.g. a payment provider callback.</summary>
    System = 4,
}

/// <summary>What must happen to reserved stock when a transition is taken.</summary>
public enum InventoryEffect : byte
{
    None = 0,

    /// <summary>Return the reserved quantity to the listing. Used when an order ends before dispatch.</summary>
    Release = 1,

    /// <summary>Count the copies as sold. Bookkeeping only; the stock was reserved at creation.</summary>
    Commit = 2,
}

/// <summary>One permitted move between order states.</summary>
public sealed record OrderTransition(
    OrderStatus From,
    OrderStatus To,
    IReadOnlySet<OrderActor> AllowedActors,
    InventoryEffect Inventory,
    bool RequiresReason);

/// <summary>
/// The complete set of legal order transitions, in one place.
/// </summary>
/// <remarks>
/// <para>Status is never assigned directly anywhere in the marketplace. Every change goes
/// through <see cref="Validate"/>, so an illegal move is impossible rather than merely
/// discouraged, and the rules can be read and tested as data.</para>
/// <para><b>Inventory.</b> Stock is reserved when the order is created, inside the same
/// transaction that writes the order, and the listing carries a check constraint forbidding a
/// negative quantity — so two buyers racing for the last copy cannot both succeed. Any ending
/// before dispatch returns the stock; delivery commits it.</para>
/// <para><b>Refunds do not restock.</b> A returned book may be damaged or may never come back.
/// The seller relists deliberately rather than the system assuming a saleable copy reappeared.</para>
/// </remarks>
public static class OrderStateMachine
{
    private static readonly IReadOnlySet<OrderActor> Buyer = new HashSet<OrderActor> { OrderActor.Buyer };
    private static readonly IReadOnlySet<OrderActor> Seller = new HashSet<OrderActor> { OrderActor.Seller };
    private static readonly IReadOnlySet<OrderActor> Admin = new HashSet<OrderActor> { OrderActor.Admin };
    private static readonly IReadOnlySet<OrderActor> SellerOrAdmin = new HashSet<OrderActor> { OrderActor.Seller, OrderActor.Admin };
    private static readonly IReadOnlySet<OrderActor> BuyerSellerAdmin = new HashSet<OrderActor> { OrderActor.Buyer, OrderActor.Seller, OrderActor.Admin };
    private static readonly IReadOnlySet<OrderActor> SystemOrAdmin = new HashSet<OrderActor> { OrderActor.System, OrderActor.Admin };
    private static readonly IReadOnlySet<OrderActor> SystemSellerAdmin = new HashSet<OrderActor> { OrderActor.System, OrderActor.Seller, OrderActor.Admin };

    /// <summary>
    /// Everyone, including the application itself.
    /// </summary>
    /// <remarks>
    /// Only <c>Pending -> Cancelled</c> uses this. An abandoned checkout has nobody left to
    /// cancel it - the buyer has gone and the seller never saw it - so the expiry sweep has to
    /// be able to act, and it acts as <see cref="OrderActor.System"/>.
    /// </remarks>
    private static readonly IReadOnlySet<OrderActor> AnyActor = new HashSet<OrderActor> { OrderActor.Buyer, OrderActor.Seller, OrderActor.Admin, OrderActor.System };

    public static readonly IReadOnlyList<OrderTransition> Transitions = new List<OrderTransition>
    {
        // Payment settles, or the seller accepts a cash-on-delivery order.
        new(OrderStatus.Pending,    OrderStatus.Confirmed,  SystemSellerAdmin, InventoryEffect.None,    false),

        // Called off before the seller commits: buyer changed their mind, payment failed, or the
        // expiry sweep reclaimed an order that was never going to be paid for. System is
        // permitted here and nowhere else - see AnyActor.
        new(OrderStatus.Pending,    OrderStatus.Cancelled,  AnyActor,          InventoryEffect.Release, true),

        // The seller will not fulfil it.
        new(OrderStatus.Pending,    OrderStatus.Rejected,   SellerOrAdmin,     InventoryEffect.Release, true),

        new(OrderStatus.Confirmed,  OrderStatus.Processing, SellerOrAdmin,     InventoryEffect.None,    false),

        // Still cancellable while nothing has been prepared.
        new(OrderStatus.Confirmed,  OrderStatus.Cancelled,  BuyerSellerAdmin,  InventoryEffect.Release, true),

        new(OrderStatus.Processing, OrderStatus.Shipped,    SellerOrAdmin,     InventoryEffect.None,    false),

        // Once preparation has started only the seller may call it off - a stock problem, say.
        new(OrderStatus.Processing, OrderStatus.Cancelled,  SellerOrAdmin,     InventoryEffect.Release, true),

        // After dispatch the only forward move is delivery. Anything else is a return, which
        // is handled as a refund from Delivered.
        new(OrderStatus.Shipped,    OrderStatus.Delivered,  SystemSellerAdmin, InventoryEffect.Commit,  false),

        // Post-delivery money back. Admin only, and never restocks.
        new(OrderStatus.Delivered,  OrderStatus.Refunded,   Admin,             InventoryEffect.None,    true),
    };

    /// <summary>States from which nothing further can happen.</summary>
    public static readonly IReadOnlySet<OrderStatus> Terminal = new HashSet<OrderStatus>
    {
        OrderStatus.Cancelled,
        OrderStatus.Rejected,
        OrderStatus.Refunded,
    };

    public static bool IsTerminal(OrderStatus status) => Terminal.Contains(status);

    /// <summary>Every state reachable from <paramref name="from"/>, ignoring who is asking.</summary>
    public static IReadOnlyList<OrderStatus> NextStates(OrderStatus from) =>
        Transitions.Where(t => t.From == from).Select(t => t.To).ToList();

    /// <summary>Every state <paramref name="actor"/> may move an order to from <paramref name="from"/>.</summary>
    public static IReadOnlyList<OrderStatus> NextStatesFor(OrderStatus from, OrderActor actor) =>
        Transitions.Where(t => t.From == from && t.AllowedActors.Contains(actor))
                   .Select(t => t.To)
                   .ToList();

    public static OrderTransition? Find(OrderStatus from, OrderStatus to) =>
        Transitions.FirstOrDefault(t => t.From == from && t.To == to);

    /// <summary>
    /// Checks a proposed transition and returns the rule that permits it.
    /// </summary>
    /// <returns>
    /// The matching transition, or a failure describing why it is not allowed. Callers turn a
    /// failure into <c>409 Conflict</c>; the message is safe to show a user.
    /// </returns>
    public static OrderTransitionResult Validate(
        OrderStatus from,
        OrderStatus to,
        OrderActor actor,
        string? reason)
    {
        if (from == to)
        {
            return OrderTransitionResult.Fail($"The order is already {from}.");
        }

        var transition = Find(from, to);
        if (transition is null)
        {
            var allowed = NextStates(from);
            var detail = allowed.Count == 0
                ? $"{from} is a final state."
                : $"From {from} an order can only move to {string.Join(", ", allowed)}.";
            return OrderTransitionResult.Fail($"An order cannot go from {from} to {to}. {detail}");
        }

        if (!transition.AllowedActors.Contains(actor))
        {
            return OrderTransitionResult.Fail(
                $"A {actor.ToString().ToLowerInvariant()} cannot move an order from {from} to {to}.");
        }

        if (transition.RequiresReason && string.IsNullOrWhiteSpace(reason))
        {
            return OrderTransitionResult.Fail($"Moving an order from {from} to {to} requires a reason.");
        }

        return OrderTransitionResult.Ok(transition);
    }
}

/// <summary>Outcome of checking a transition.</summary>
public sealed class OrderTransitionResult
{
    private OrderTransitionResult(bool allowed, OrderTransition? transition, string? error)
    {
        IsAllowed = allowed;
        Transition = transition;
        Error = error;
    }

    public bool IsAllowed { get; }
    public OrderTransition? Transition { get; }
    public string? Error { get; }

    public static OrderTransitionResult Ok(OrderTransition transition) => new(true, transition, null);
    public static OrderTransitionResult Fail(string error) => new(false, null, error);
}
