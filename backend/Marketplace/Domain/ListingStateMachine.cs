namespace Marketplace.Domain;

/// <summary>Who is attempting a listing state change.</summary>
public enum ListingActor : byte
{
    /// <summary>The user who owns the listing. Never merely "a seller" — ownership is checked
    /// against <c>Listing.SellerUserId</c>, since any user may sell.</summary>
    Owner = 1,

    /// <summary>A user holding the moderation permission.</summary>
    Moderator = 2,

    System = 3,
}

/// <summary>One permitted move between listing states.</summary>
public sealed record ListingTransition(
    ListingStatus From,
    ListingStatus To,
    IReadOnlySet<ListingActor> AllowedActors,
    bool RequiresReason,
    ModerationDecision? RecordsDecision);

/// <summary>
/// The listing lifecycle, from draft to published and every way out of it.
/// </summary>
/// <remarks>
/// <para>Approval and publication are separate states on purpose. A moderator approving a
/// listing normally publishes it in the same action, but keeping <see cref="ListingStatus.Approved"/>
/// distinct means a seller can take a listing off sale and put it back without re-entering the
/// moderation queue — an everyday need that would otherwise create needless moderation work.</para>
/// <para>Any transition whose <c>RecordsDecision</c> is set also writes a
/// <see cref="ListingModeration"/> row, so who decided what, when and why is always recoverable.</para>
/// </remarks>
public static class ListingStateMachine
{
    private static readonly IReadOnlySet<ListingActor> Owner = new HashSet<ListingActor> { ListingActor.Owner };
    private static readonly IReadOnlySet<ListingActor> Moderator = new HashSet<ListingActor> { ListingActor.Moderator };
    private static readonly IReadOnlySet<ListingActor> OwnerOrModerator = new HashSet<ListingActor> { ListingActor.Owner, ListingActor.Moderator };

    public static readonly IReadOnlyList<ListingTransition> Transitions = new List<ListingTransition>
    {
        // Seller finishes editing and submits for review.
        new(ListingStatus.Draft,             ListingStatus.PendingModeration, Owner,            false, null),

        // Moderator decisions.
        new(ListingStatus.PendingModeration, ListingStatus.Approved,          Moderator,        false, ModerationDecision.Approved),
        new(ListingStatus.PendingModeration, ListingStatus.Rejected,          Moderator,        true,  ModerationDecision.Rejected),
        new(ListingStatus.PendingModeration, ListingStatus.ChangesRequested,  Moderator,        true,  ModerationDecision.ChangesRequested),

        // Approval normally goes live immediately; the service performs this straight after
        // recording the approval.
        new(ListingStatus.Approved,          ListingStatus.Published,         OwnerOrModerator, false, null),

        // Seller takes it off sale, and puts it back, without re-moderation.
        new(ListingStatus.Published,         ListingStatus.Approved,          Owner,            false, null),

        // Changes were requested: back to the seller to edit and resubmit.
        new(ListingStatus.ChangesRequested,  ListingStatus.Draft,             Owner,            false, null),

        // A rejected listing can be reworked and tried again.
        new(ListingStatus.Rejected,          ListingStatus.Draft,             Owner,            false, null),

        // Moderator pulls a live listing.
        new(ListingStatus.Published,         ListingStatus.Suspended,         Moderator,        true,  ModerationDecision.Suspended),
        new(ListingStatus.Approved,          ListingStatus.Suspended,         Moderator,        true,  ModerationDecision.Suspended),

        // Only a moderator can lift a suspension. It returns to Approved, not straight to
        // Published, so restoring it to sale stays a deliberate act.
        new(ListingStatus.Suspended,         ListingStatus.Approved,          Moderator,        false, ModerationDecision.Reinstated),

        // Seller withdraws. Terminal, and the row remains so existing orders still resolve.
        new(ListingStatus.Draft,             ListingStatus.Archived,          Owner,            false, null),
        new(ListingStatus.Approved,          ListingStatus.Archived,          Owner,            false, null),
        new(ListingStatus.Published,         ListingStatus.Archived,          Owner,            false, null),
        new(ListingStatus.Rejected,          ListingStatus.Archived,          Owner,            false, null),
        new(ListingStatus.ChangesRequested,  ListingStatus.Archived,          Owner,            false, null),
    };

    /// <summary>The only status from which a listing can be bought. Availability also depends
    /// on quantity — see <see cref="Listing.IsPurchasable"/>.</summary>
    public const ListingStatus Purchasable = ListingStatus.Published;

    /// <summary>Statuses a moderator queue should show as awaiting action.</summary>
    public static readonly IReadOnlySet<ListingStatus> AwaitingModeration = new HashSet<ListingStatus>
    {
        ListingStatus.PendingModeration,
    };

    public static IReadOnlyList<ListingStatus> NextStates(ListingStatus from) =>
        Transitions.Where(t => t.From == from).Select(t => t.To).ToList();

    public static IReadOnlyList<ListingStatus> NextStatesFor(ListingStatus from, ListingActor actor) =>
        Transitions.Where(t => t.From == from && t.AllowedActors.Contains(actor))
                   .Select(t => t.To)
                   .ToList();

    public static ListingTransition? Find(ListingStatus from, ListingStatus to) =>
        Transitions.FirstOrDefault(t => t.From == from && t.To == to);

    /// <summary>Checks a proposed transition and returns the rule that permits it.</summary>
    public static ListingTransitionResult Validate(
        ListingStatus from,
        ListingStatus to,
        ListingActor actor,
        string? reason)
    {
        if (from == to)
        {
            return ListingTransitionResult.Fail($"The listing is already {from}.");
        }

        var transition = Find(from, to);
        if (transition is null)
        {
            var allowed = NextStates(from);
            var detail = allowed.Count == 0
                ? $"{from} is a final state."
                : $"From {from} a listing can only move to {string.Join(", ", allowed)}.";
            return ListingTransitionResult.Fail($"A listing cannot go from {from} to {to}. {detail}");
        }

        if (!transition.AllowedActors.Contains(actor))
        {
            return ListingTransitionResult.Fail(
                $"A {actor.ToString().ToLowerInvariant()} cannot move a listing from {from} to {to}.");
        }

        if (transition.RequiresReason && string.IsNullOrWhiteSpace(reason))
        {
            return ListingTransitionResult.Fail($"Moving a listing from {from} to {to} requires a reason.");
        }

        return ListingTransitionResult.Ok(transition);
    }
}

/// <summary>Outcome of checking a listing transition.</summary>
public sealed class ListingTransitionResult
{
    private ListingTransitionResult(bool allowed, ListingTransition? transition, string? error)
    {
        IsAllowed = allowed;
        Transition = transition;
        Error = error;
    }

    public bool IsAllowed { get; }
    public ListingTransition? Transition { get; }
    public string? Error { get; }

    public static ListingTransitionResult Ok(ListingTransition transition) => new(true, transition, null);
    public static ListingTransitionResult Fail(string error) => new(false, null, error);
}
