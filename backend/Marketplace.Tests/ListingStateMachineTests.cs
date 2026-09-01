using System;
using System.Collections.Generic;
using System.Linq;
using Marketplace.Domain;
using Xunit;

namespace Marketplace.Tests;

/// <summary>
/// The listing lifecycle and its moderation rules. The central guarantee, tested several ways
/// below: nothing a buyer can reach is purchasable unless a moderator approved it and the
/// seller published it.
/// </summary>
public class ListingStateMachineTests
{
    private static IEnumerable<ListingStatus> AllStatuses =>
        Enum.GetValues(typeof(ListingStatus)).Cast<ListingStatus>();

    // ---- the approved path -------------------------------------------------------

    [Fact]
    public void The_submission_and_approval_path_is_permitted()
    {
        Assert.True(ListingStateMachine
            .Validate(ListingStatus.Draft, ListingStatus.PendingModeration, ListingActor.Owner, null).IsAllowed);

        Assert.True(ListingStateMachine
            .Validate(ListingStatus.PendingModeration, ListingStatus.Approved, ListingActor.Moderator, null).IsAllowed);

        Assert.True(ListingStateMachine
            .Validate(ListingStatus.Approved, ListingStatus.Published, ListingActor.Moderator, null).IsAllowed);
    }

    // ---- the guarantee that matters ----------------------------------------------

    [Fact]
    public void A_draft_can_never_reach_Published_without_passing_moderation()
    {
        // Breadth-first over every path a seller alone could take from Draft.
        var reachable = new HashSet<ListingStatus> { ListingStatus.Draft };
        var frontier = new Queue<ListingStatus>(reachable);

        while (frontier.Count > 0)
        {
            var current = frontier.Dequeue();
            foreach (var next in ListingStateMachine.NextStatesFor(current, ListingActor.Owner))
            {
                if (reachable.Add(next))
                {
                    frontier.Enqueue(next);
                }
            }
        }

        Assert.DoesNotContain(ListingStatus.Published, reachable);
        Assert.DoesNotContain(ListingStatus.Approved, reachable);
    }

    [Fact]
    public void Only_a_moderator_can_approve()
    {
        foreach (var actor in new[] { ListingActor.Owner, ListingActor.System })
        {
            Assert.False(ListingStateMachine
                .Validate(ListingStatus.PendingModeration, ListingStatus.Approved, actor, null).IsAllowed);
        }
    }

    [Fact]
    public void Published_is_the_only_purchasable_status()
    {
        Assert.Equal(ListingStatus.Published, ListingStateMachine.Purchasable);
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.PendingModeration)]
    [InlineData(ListingStatus.Approved)]
    [InlineData(ListingStatus.ChangesRequested)]
    [InlineData(ListingStatus.Rejected)]
    [InlineData(ListingStatus.Suspended)]
    [InlineData(ListingStatus.Archived)]
    public void No_other_status_is_purchasable(ListingStatus status)
    {
        var listing = new Listing { Status = status, QuantityAvailable = 5 };

        Assert.False(listing.IsPurchasable);
    }

    [Fact]
    public void A_published_listing_with_stock_is_purchasable()
    {
        var listing = new Listing { Status = ListingStatus.Published, QuantityAvailable = 1 };

        Assert.True(listing.IsPurchasable);
    }

    [Fact]
    public void A_published_listing_with_no_stock_is_not_purchasable()
    {
        // Sold out is derived, never stored, so it cannot disagree with the quantity.
        var listing = new Listing { Status = ListingStatus.Published, QuantityAvailable = 0 };

        Assert.False(listing.IsPurchasable);
    }

    [Fact]
    public void A_soft_deleted_listing_is_not_purchasable_whatever_its_status()
    {
        var listing = new Listing
        {
            Status = ListingStatus.Published,
            QuantityAvailable = 3,
            DeletedAt = DateTime.UtcNow,
        };

        Assert.False(listing.IsPurchasable);
    }

    // ---- suspension --------------------------------------------------------------

    [Fact]
    public void A_seller_cannot_lift_their_own_suspension()
    {
        Assert.False(ListingStateMachine
            .Validate(ListingStatus.Suspended, ListingStatus.Approved, ListingActor.Owner, null).IsAllowed);

        Assert.True(ListingStateMachine
            .Validate(ListingStatus.Suspended, ListingStatus.Approved, ListingActor.Moderator, null).IsAllowed);
    }

    [Fact]
    public void Lifting_a_suspension_does_not_put_the_listing_straight_back_on_sale()
    {
        // Reinstating returns it to Approved; going live again is a separate deliberate step.
        Assert.Equal(
            new[] { ListingStatus.Approved },
            ListingStateMachine.NextStatesFor(ListingStatus.Suspended, ListingActor.Moderator));
    }

    [Fact]
    public void A_seller_cannot_archive_their_way_around_a_suspension()
    {
        Assert.False(ListingStateMachine
            .Validate(ListingStatus.Suspended, ListingStatus.Archived, ListingActor.Owner, null).IsAllowed);
    }

    // ---- taking a listing off sale -----------------------------------------------

    [Fact]
    public void A_seller_can_take_a_listing_off_sale_and_put_it_back_without_re_moderation()
    {
        Assert.True(ListingStateMachine
            .Validate(ListingStatus.Published, ListingStatus.Approved, ListingActor.Owner, null).IsAllowed);

        Assert.True(ListingStateMachine
            .Validate(ListingStatus.Approved, ListingStatus.Published, ListingActor.Owner, null).IsAllowed);
    }

    // ---- reasons and audit -------------------------------------------------------

    [Theory]
    [InlineData(ListingStatus.Rejected)]
    [InlineData(ListingStatus.ChangesRequested)]
    public void Refusing_a_listing_requires_a_reason(ListingStatus to)
    {
        var result = ListingStateMachine
            .Validate(ListingStatus.PendingModeration, to, ListingActor.Moderator, null);

        Assert.False(result.IsAllowed);
        Assert.Contains("reason", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Suspending_requires_a_reason()
    {
        Assert.False(ListingStateMachine
            .Validate(ListingStatus.Published, ListingStatus.Suspended, ListingActor.Moderator, null).IsAllowed);
    }

    [Fact]
    public void Every_moderator_decision_is_recorded()
    {
        var moderatorMoves = ListingStateMachine.Transitions
            .Where(t => t.AllowedActors.Contains(ListingActor.Moderator)
                        && !t.AllowedActors.Contains(ListingActor.Owner));

        Assert.All(moderatorMoves, t => Assert.NotNull(t.RecordsDecision));
    }

    // ---- exhaustive guard --------------------------------------------------------

    [Fact]
    public void Every_pair_not_in_the_transition_table_is_refused_for_every_actor()
    {
        var declared = ListingStateMachine.Transitions.Select(t => (t.From, t.To)).ToHashSet();

        foreach (var from in AllStatuses)
        foreach (var to in AllStatuses)
        {
            if (from == to || declared.Contains((from, to)))
            {
                continue;
            }

            foreach (var actor in Enum.GetValues(typeof(ListingActor)).Cast<ListingActor>())
            {
                Assert.False(
                    ListingStateMachine.Validate(from, to, actor, "a reason").IsAllowed,
                    $"{from} -> {to} was allowed for {actor} but is not declared");
            }
        }
    }

    [Fact]
    public void Archived_is_final()
    {
        Assert.Empty(ListingStateMachine.NextStates(ListingStatus.Archived));
    }
}
