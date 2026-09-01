using System;
using System.Collections.Generic;
using System.Linq;
using Marketplace.Domain;
using Xunit;

namespace Marketplace.Tests;

/// <summary>
/// The payment lifecycle. The rule these tests exist to protect: a payment can only become
/// Succeeded with confirmation from the provider. "Do not fake successful payments" has to be
/// enforced by the state machine, not by the discipline of whoever writes the next provider.
/// </summary>
public class PaymentStateMachineTests
{
    private static IEnumerable<PaymentStatus> AllStatuses =>
        Enum.GetValues(typeof(PaymentStatus)).Cast<PaymentStatus>();

    // ---- the rule that matters most ----------------------------------------------

    [Fact]
    public void No_payment_can_succeed_without_provider_confirmation()
    {
        foreach (var from in AllStatuses)
        {
            var result = PaymentStateMachine.Validate(
                from,
                PaymentStatus.Succeeded,
                hasProviderConfirmation: false,
                reason: "looks fine to me");

            Assert.False(result.IsAllowed, $"{from} -> Succeeded was allowed without confirmation");
        }
    }

    [Fact]
    public void Every_transition_into_Succeeded_demands_confirmation()
    {
        var intoSucceeded = PaymentStateMachine.Transitions.Where(t => t.To == PaymentStatus.Succeeded);

        Assert.NotEmpty(intoSucceeded);
        Assert.All(intoSucceeded, t => Assert.True(t.RequiresProviderConfirmation));
    }

    [Fact]
    public void A_refund_also_demands_provider_confirmation()
    {
        Assert.True(PaymentStateMachine.Find(PaymentStatus.Succeeded, PaymentStatus.Refunded)!
            .RequiresProviderConfirmation);
    }

    // ---- online provider flow ----------------------------------------------------

    [Fact]
    public void An_online_payment_runs_pending_then_initiated_then_succeeded()
    {
        Assert.True(PaymentStateMachine
            .Validate(PaymentStatus.Pending, PaymentStatus.Initiated, false, null).IsAllowed);

        Assert.True(PaymentStateMachine
            .Validate(PaymentStatus.Initiated, PaymentStatus.Succeeded, true, null).IsAllowed);
    }

    [Fact]
    public void A_failed_payment_can_be_retried_without_a_new_record()
    {
        Assert.True(PaymentStateMachine
            .Validate(PaymentStatus.Failed, PaymentStatus.Initiated, false, null).IsAllowed);
    }

    // ---- cash on delivery is a real method, not a bypass -------------------------

    [Fact]
    public void Cash_on_delivery_succeeds_only_when_collection_is_confirmed()
    {
        Assert.False(PaymentStateMachine
            .Validate(PaymentStatus.Pending, PaymentStatus.Succeeded, false, null).IsAllowed);

        Assert.True(PaymentStateMachine
            .Validate(PaymentStatus.Pending, PaymentStatus.Succeeded, true, null).IsAllowed);
    }

    // ---- terminal states ---------------------------------------------------------

    [Theory]
    [InlineData(PaymentStatus.Cancelled)]
    [InlineData(PaymentStatus.Refunded)]
    public void Terminal_payment_states_have_no_way_out(PaymentStatus terminal)
    {
        Assert.Empty(PaymentStateMachine.NextStates(terminal));
    }

    [Fact]
    public void A_succeeded_payment_can_only_be_refunded()
    {
        Assert.Equal(new[] { PaymentStatus.Refunded }, PaymentStateMachine.NextStates(PaymentStatus.Succeeded));
    }

    [Fact]
    public void A_cancelled_payment_cannot_be_revived()
    {
        foreach (var to in AllStatuses)
        {
            Assert.False(PaymentStateMachine.Validate(PaymentStatus.Cancelled, to, true, "reason").IsAllowed);
        }
    }

    // ---- reasons -----------------------------------------------------------------

    [Fact]
    public void Failing_or_cancelling_requires_a_reason()
    {
        Assert.False(PaymentStateMachine
            .Validate(PaymentStatus.Initiated, PaymentStatus.Failed, false, null).IsAllowed);

        Assert.False(PaymentStateMachine
            .Validate(PaymentStatus.Pending, PaymentStatus.Cancelled, false, null).IsAllowed);
    }

    // ---- exhaustive guard --------------------------------------------------------

    [Fact]
    public void Every_pair_not_in_the_transition_table_is_refused()
    {
        var declared = PaymentStateMachine.Transitions.Select(t => (t.From, t.To)).ToHashSet();

        foreach (var from in AllStatuses)
        foreach (var to in AllStatuses)
        {
            if (from == to || declared.Contains((from, to)))
            {
                continue;
            }

            Assert.False(
                PaymentStateMachine.Validate(from, to, true, "a reason").IsAllowed,
                $"{from} -> {to} was allowed but is not declared");
        }
    }
}
