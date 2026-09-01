namespace Marketplace.Domain;

/// <summary>One permitted move between payment states.</summary>
public sealed record PaymentTransition(
    PaymentStatus From,
    PaymentStatus To,
    bool RequiresProviderConfirmation,
    bool RequiresReason);

/// <summary>
/// The payment lifecycle, shared by every provider.
/// </summary>
/// <remarks>
/// <para>The rule that matters: <see cref="PaymentStatus.Succeeded"/> may only be written by a
/// transition marked <c>RequiresProviderConfirmation</c>, and the payment service will only take
/// such a transition when it holds a verified response from the provider. There is no path that
/// marks a payment successful because a client said so, and no test double is wired into
/// production configuration.</para>
/// <para>Cash on delivery is a real payment method, not a bypass. Its payment stays
/// <see cref="PaymentStatus.Pending"/> from checkout until the seller confirms delivery, at
/// which point cash collection is the confirmation.</para>
/// </remarks>
public static class PaymentStateMachine
{
    public static readonly IReadOnlyList<PaymentTransition> Transitions = new List<PaymentTransition>
    {
        // Handed to an online provider; the buyer is redirected.
        new(PaymentStatus.Pending,   PaymentStatus.Initiated, false, false),

        // Cash on delivery: money collected at the door, confirmed on delivery.
        new(PaymentStatus.Pending,   PaymentStatus.Succeeded, true,  false),

        // Buyer abandoned checkout, or the order was cancelled before payment.
        new(PaymentStatus.Pending,   PaymentStatus.Cancelled, false, true),

        // Online provider verified the transaction.
        new(PaymentStatus.Initiated, PaymentStatus.Succeeded, true,  false),

        new(PaymentStatus.Initiated, PaymentStatus.Failed,    false, true),
        new(PaymentStatus.Initiated, PaymentStatus.Cancelled, false, true),

        // A failed attempt can be retried without creating a second payment record.
        new(PaymentStatus.Failed,    PaymentStatus.Initiated, false, false),

        new(PaymentStatus.Succeeded, PaymentStatus.Refunded,  true,  true),
    };

    public static readonly IReadOnlySet<PaymentStatus> Terminal = new HashSet<PaymentStatus>
    {
        PaymentStatus.Cancelled,
        PaymentStatus.Refunded,
    };

    public static IReadOnlyList<PaymentStatus> NextStates(PaymentStatus from) =>
        Transitions.Where(t => t.From == from).Select(t => t.To).ToList();

    public static PaymentTransition? Find(PaymentStatus from, PaymentStatus to) =>
        Transitions.FirstOrDefault(t => t.From == from && t.To == to);

    /// <summary>
    /// Checks a proposed payment transition.
    /// </summary>
    /// <param name="hasProviderConfirmation">
    /// True only when the caller holds a verified response from the payment provider, or has
    /// recorded cash collection on delivery. Transitions requiring confirmation are refused
    /// without it — which is what stops a payment from ever being faked into success.
    /// </param>
    public static PaymentTransitionResult Validate(
        PaymentStatus from,
        PaymentStatus to,
        bool hasProviderConfirmation,
        string? reason)
    {
        if (from == to)
        {
            return PaymentTransitionResult.Fail($"The payment is already {from}.");
        }

        var transition = Find(from, to);
        if (transition is null)
        {
            var allowed = NextStates(from);
            var detail = allowed.Count == 0
                ? $"{from} is a final state."
                : $"From {from} a payment can only move to {string.Join(", ", allowed)}.";
            return PaymentTransitionResult.Fail($"A payment cannot go from {from} to {to}. {detail}");
        }

        if (transition.RequiresProviderConfirmation && !hasProviderConfirmation)
        {
            return PaymentTransitionResult.Fail(
                $"Moving a payment from {from} to {to} requires confirmation from the payment provider.");
        }

        if (transition.RequiresReason && string.IsNullOrWhiteSpace(reason))
        {
            return PaymentTransitionResult.Fail($"Moving a payment from {from} to {to} requires a reason.");
        }

        return PaymentTransitionResult.Ok(transition);
    }
}

/// <summary>Outcome of checking a payment transition.</summary>
public sealed class PaymentTransitionResult
{
    private PaymentTransitionResult(bool allowed, PaymentTransition? transition, string? error)
    {
        IsAllowed = allowed;
        Transition = transition;
        Error = error;
    }

    public bool IsAllowed { get; }
    public PaymentTransition? Transition { get; }
    public string? Error { get; }

    public static PaymentTransitionResult Ok(PaymentTransition transition) => new(true, transition, null);
    public static PaymentTransitionResult Fail(string error) => new(false, null, error);
}
