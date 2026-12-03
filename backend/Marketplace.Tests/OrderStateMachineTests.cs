using System;
using System.Collections.Generic;
using System.Linq;
using Marketplace.Domain;
using Xunit;

namespace Marketplace.Tests;

/// <summary>
/// The order lifecycle. These tests exist because "don't allow arbitrary status updates" is
/// only true if every illegal move is actually refused, including the ones nobody thought of -
/// so the exhaustive test below walks all 64 status pairs rather than a chosen few.
/// </summary>
public class OrderStateMachineTests
{
    private static IEnumerable<OrderStatus> AllStatuses =>
        Enum.GetValues(typeof(OrderStatus)).Cast<OrderStatus>();

    // ---- the happy path ----------------------------------------------------------

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Confirmed, OrderActor.System)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Processing, OrderActor.Seller)]
    [InlineData(OrderStatus.Processing, OrderStatus.Shipped, OrderActor.Seller)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered, OrderActor.Seller)]
    public void The_fulfilment_path_is_permitted(OrderStatus from, OrderStatus to, OrderActor actor)
    {
        Assert.True(OrderStateMachine.Validate(from, to, actor, null).IsAllowed);
    }

    // ---- the exhaustive guard ----------------------------------------------------

    [Fact]
    public void Every_pair_not_in_the_transition_table_is_refused_for_every_actor()
    {
        var declared = OrderStateMachine.Transitions
            .Select(t => (t.From, t.To))
            .ToHashSet();

        foreach (var from in AllStatuses)
        foreach (var to in AllStatuses)
        {
            if (from == to || declared.Contains((from, to)))
            {
                continue;
            }

            foreach (var actor in Enum.GetValues(typeof(OrderActor)).Cast<OrderActor>())
            {
                var result = OrderStateMachine.Validate(from, to, actor, "a reason");

                Assert.False(result.IsAllowed, $"{from} -> {to} was allowed for {actor} but is not declared");
                Assert.False(string.IsNullOrWhiteSpace(result.Error));
            }
        }
    }

    [Fact]
    public void A_status_cannot_transition_to_itself()
    {
        foreach (var status in AllStatuses)
        {
            Assert.False(OrderStateMachine.Validate(status, status, OrderActor.Admin, "reason").IsAllowed);
        }
    }

    // ---- terminal states ---------------------------------------------------------

    [Theory]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Rejected)]
    [InlineData(OrderStatus.Refunded)]
    public void Terminal_states_have_no_way_out(OrderStatus terminal)
    {
        Assert.True(OrderStateMachine.IsTerminal(terminal));
        Assert.Empty(OrderStateMachine.NextStates(terminal));
    }

    [Fact]
    public void Delivered_is_final_except_for_a_refund()
    {
        Assert.Equal(new[] { OrderStatus.Refunded }, OrderStateMachine.NextStates(OrderStatus.Delivered));
    }

    // ---- who may do what ---------------------------------------------------------

    [Fact]
    public void A_buyer_cannot_confirm_their_own_order()
    {
        // Confirmation follows payment or seller acceptance, never the buyer's say-so.
        Assert.False(OrderStateMachine
            .Validate(OrderStatus.Pending, OrderStatus.Confirmed, OrderActor.Buyer, null).IsAllowed);
    }

    [Fact]
    public void A_buyer_cannot_reject_an_order()
    {
        Assert.False(OrderStateMachine
            .Validate(OrderStatus.Pending, OrderStatus.Rejected, OrderActor.Buyer, "no").IsAllowed);
    }

    [Fact]
    public void A_buyer_cannot_cancel_once_the_seller_is_preparing_it()
    {
        Assert.True(OrderStateMachine
            .Validate(OrderStatus.Confirmed, OrderStatus.Cancelled, OrderActor.Buyer, "changed my mind").IsAllowed);

        Assert.False(OrderStateMachine
            .Validate(OrderStatus.Processing, OrderStatus.Cancelled, OrderActor.Buyer, "changed my mind").IsAllowed);
    }

    [Fact]
    public void A_buyer_cannot_mark_their_own_order_delivered()
    {
        Assert.False(OrderStateMachine
            .Validate(OrderStatus.Shipped, OrderStatus.Delivered, OrderActor.Buyer, null).IsAllowed);
    }

    [Fact]
    public void Only_an_admin_can_refund()
    {
        foreach (var actor in new[] { OrderActor.Buyer, OrderActor.Seller, OrderActor.System })
        {
            Assert.False(OrderStateMachine
                .Validate(OrderStatus.Delivered, OrderStatus.Refunded, actor, "returned").IsAllowed);
        }

        Assert.True(OrderStateMachine
            .Validate(OrderStatus.Delivered, OrderStatus.Refunded, OrderActor.Admin, "returned").IsAllowed);
    }

    [Fact]
    public void A_shipped_order_cannot_be_cancelled_by_anyone()
    {
        foreach (var actor in Enum.GetValues(typeof(OrderActor)).Cast<OrderActor>())
        {
            Assert.False(OrderStateMachine
                .Validate(OrderStatus.Shipped, OrderStatus.Cancelled, actor, "too late").IsAllowed);
        }
    }

    // ---- the expiry sweep ---------------------------------------------------------

    [Fact]
    public void The_system_may_cancel_a_pending_order()
    {
        // The expiry sweep acts as System. An abandoned checkout has nobody else left to cancel
        // it: the buyer has gone and the seller never saw it.
        var result = OrderStateMachine.Validate(
            OrderStatus.Pending, OrderStatus.Cancelled, OrderActor.System, "Expired before payment.");

        Assert.True(result.IsAllowed, result.Error);
        Assert.Equal(InventoryEffect.Release, result.Transition!.Inventory);
    }

    [Fact]
    public void The_system_may_not_cancel_an_order_a_seller_has_already_committed_to()
    {
        // System is permitted on Pending -> Cancelled only. Once a seller has confirmed or
        // started preparing an order, calling it off is a human decision.
        foreach (var from in new[] { OrderStatus.Confirmed, OrderStatus.Processing })
        {
            Assert.False(
                OrderStateMachine.Validate(from, OrderStatus.Cancelled, OrderActor.System, "expired").IsAllowed,
                $"System should not be able to cancel a {from} order");
        }
    }

    // ---- reasons -----------------------------------------------------------------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Cancelling_without_a_reason_is_refused(string? reason)
    {
        var result = OrderStateMachine.Validate(OrderStatus.Pending, OrderStatus.Cancelled, OrderActor.Buyer, reason);

        Assert.False(result.IsAllowed);
        Assert.Contains("reason", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Progressing_normally_does_not_require_a_reason()
    {
        Assert.True(OrderStateMachine
            .Validate(OrderStatus.Confirmed, OrderStatus.Processing, OrderActor.Seller, null).IsAllowed);
    }

    // ---- inventory ---------------------------------------------------------------

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Pending, OrderStatus.Rejected)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Processing, OrderStatus.Cancelled)]
    public void Ending_an_order_before_dispatch_releases_the_reserved_stock(OrderStatus from, OrderStatus to)
    {
        Assert.Equal(InventoryEffect.Release, OrderStateMachine.Find(from, to)!.Inventory);
    }

    [Fact]
    public void Delivery_commits_the_stock()
    {
        Assert.Equal(
            InventoryEffect.Commit,
            OrderStateMachine.Find(OrderStatus.Shipped, OrderStatus.Delivered)!.Inventory);
    }

    [Fact]
    public void A_refund_does_not_silently_restock()
    {
        // A returned book may be damaged or may never arrive. Relisting is the seller's call.
        Assert.Equal(
            InventoryEffect.None,
            OrderStateMachine.Find(OrderStatus.Delivered, OrderStatus.Refunded)!.Inventory);
    }

    [Fact]
    public void Stock_is_released_exactly_once_on_any_path_out_of_an_active_order()
    {
        // No path may release twice, which would inflate available quantity.
        foreach (var transition in OrderStateMachine.Transitions.Where(t => t.Inventory == InventoryEffect.Release))
        {
            Assert.True(
                OrderStateMachine.IsTerminal(transition.To),
                $"{transition.From} -> {transition.To} releases stock but is not terminal, so it could release again");
        }
    }
}
