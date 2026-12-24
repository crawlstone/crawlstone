using System.Linq.Expressions;
using Marten;
using Marten.Patching;

namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>One transaction on one job's lane and deliveries, under the lane's lock.</summary>
internal sealed class WebhookLaneChange(IDocumentSession session, WebhookLane lane, DateTimeOffset now)
{
    private const int AtOnce = 4;

    internal const string StaysSilent = "The receiver has given no answer for too long.";

    internal const string Cancelled = "The job was cancelled.";

    public WebhookLane Lane { get; private set; } = lane;

    /// <summary>What this change gave up beside the deliveries it settled.</summary>
    public WebhookLoss? Loss { get; private set; }

    /// <summary>Whether the events began to wait for a secret with this change.</summary>
    public bool IsHeldUp { get; private set; }

    /// <summary>
    /// What is due, all of one kind: the start arrives before the first page, and the end after the last one. Those
    /// that were tried less go first, so one the receiver never answers doesn't keep the others waiting.
    /// </summary>
    public async Task<IReadOnlyList<WebhookDelivery>> FindDueAsync(CancellationToken cancellationToken)
    {
        var due = await session
            .Query<WebhookDelivery>()
            .Where(delivery => delivery.JobId == Lane.Id
                && delivery.State == WebhookDeliveryState.Pending
                && delivery.DueAt <= now)
            .OrderBy(delivery => delivery.Tries)
            .ThenBy(delivery => delivery.Number)
            .Take(Lane.SilentSince is null ? AtOnce : 1)
            .ToListAsync(cancellationToken);

        return
        [
            .. due.TakeWhile(delivery => delivery.Event == due[0].Event)
        ];
    }

    /// <summary>Removes the lane, unless something still waits for its next try.</summary>
    public async Task CloseAsync(CancellationToken cancellationToken)
    {
        var isWaiting = await session
            .Query<WebhookDelivery>()
            .AnyAsync(
                delivery => delivery.JobId == Lane.Id && delivery.State == WebhookDeliveryState.Pending,
                cancellationToken);
        if (isWaiting) return;

        session.Delete<WebhookLane>(Lane.Id);
        await session.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Gives up what waits but the end, which only a job of Firecrawl's facade tells of a cancel. Without one the lane
    /// goes too. Whether there is one.
    /// </summary>
    public async Task<bool> DropAsync(CancellationToken cancellationToken)
    {
        await GiveUpAsync(
            delivery => delivery.JobId == Lane.Id
                && delivery.State == WebhookDeliveryState.Pending
                && delivery.Event != WebhookEvent.Completed,
            Cancelled,
            cancellationToken);

        var hasEnd = await session
            .Query<WebhookDelivery>()
            .AnyAsync(
                delivery => delivery.JobId == Lane.Id
                    && delivery.State == WebhookDeliveryState.Pending
                    && delivery.Event == WebhookEvent.Completed,
                cancellationToken);

        if (hasEnd) session.Store(Lane.Dropped());
        else session.Delete<WebhookLane>(Lane.Id);
        await session.SaveChangesAsync(cancellationToken);

        return hasEnd;
    }

    public async Task TakeAsync(Guid hold, DateTimeOffset until, CancellationToken cancellationToken)
    {
        session.Store(Lane.Taken(hold, until));
        await session.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Records what came of the deliveries, and gives them back as they are now.</summary>
    public async Task<IReadOnlyList<WebhookDelivery>> SettleAsync(
        IReadOnlyList<WebhookDelivery> deliveries, IReadOnlyList<WebhookResult> results,
        CancellationToken cancellationToken)
    {
        var settled = deliveries
            .Zip(results, (delivery, result) => delivery.After(result, now))
            .ToList();

        Lane = Lane.Released();

        if (results.All(result => result.IsUnsigned)) settled = await RestUnsignedAsync(settled, cancellationToken);
        else if (Lane.IsUnsigned) SignAgain(settled);

        if (results.Any(result => result.IsAnswered)) Lane = Lane.Heard();
        else if (!Lane.IsCancelled && results.Any(result => result.IsSilence))
            settled = await GoSilentAsync(settled, cancellationToken);

        session.Store(Lane);
        session.Store<WebhookDelivery>(settled);
        await session.SaveChangesAsync(cancellationToken);

        return settled;
    }

    // No event is to blame, so none loses a try; all of them say what they wait for, but not for ever
    private async Task<List<WebhookDelivery>> RestUnsignedAsync(
        List<WebhookDelivery> settled, CancellationToken cancellationToken)
    {
        IsHeldUp = !Lane.IsUnsigned;
        Lane = Lane.Unsigned(now + WebhookLane.UnsignedRest);

        var oldest = now - WebhookLane.LongestUnsigned;
        var reason = settled[0].Error!;
        Guid[] saved = [.. settled.Select(delivery => delivery.Id)];

        await GiveUpAsync(
            delivery => delivery.JobId == Lane.Id
                && delivery.State == WebhookDeliveryState.Pending
                && delivery.CreatedAt <= oldest
                && !delivery.Id.IsOneOf(saved),
            reason,
            cancellationToken);

        session
            .Patch<WebhookDelivery>(delivery => delivery.JobId == Lane.Id
                && delivery.State == WebhookDeliveryState.Pending
                && delivery.CreatedAt > oldest
                && string.IsNullOrEmpty(delivery.Error)
                && !delivery.Id.IsOneOf(saved))
            .Set(delivery => delivery.Error, reason);

        return
        [
            .. settled.Select(delivery => delivery.CreatedAt <= oldest ? delivery.GivenUp(reason) : delivery)
        ];
    }

    // They wait for their time alone again
    private void SignAgain(List<WebhookDelivery> settled)
    {
        Guid[] saved = [.. settled.Select(delivery => delivery.Id)];
        Lane = Lane.Signed();

        session
            .Patch<WebhookDelivery>(delivery => delivery.JobId == Lane.Id
                && delivery.State == WebhookDeliveryState.Pending
                && !delivery.Id.IsOneOf(saved))
            .Set(delivery => delivery.Error, null);
    }

    // After as many tries as a single delivery gets, all that waited since the first of them are given up
    private async Task<List<WebhookDelivery>> GoSilentAsync(
        List<WebhookDelivery> settled, CancellationToken cancellationToken)
    {
        var since = Lane.SilentSince ?? now;
        var tries = Lane.SilentTries + 1;

        if (WebhookSchedule.NextAfter(tries, now) is { } next)
        {
            Lane = Lane.Silent(since, tries, next);
            return settled;
        }

        Guid[] saved = [.. settled.Select(delivery => delivery.Id)];

        await GiveUpAsync(
            delivery => delivery.JobId == Lane.Id
                && delivery.State == WebhookDeliveryState.Pending
                && delivery.CreatedAt <= since
                && !delivery.Id.IsOneOf(saved),
            StaysSilent,
            cancellationToken);

        // Later ones have not had their time yet
        Lane = Lane.Silent(now, 1, WebhookSchedule.NextAfter(1, now)!.Value);

        return
        [
            .. settled.Select(delivery =>
                delivery.State is WebhookDeliveryState.Pending && delivery.CreatedAt <= since
                    ? delivery.GivenUp(StaysSilent)
                    : delivery)
        ];
    }

    private async Task GiveUpAsync(
        Expression<Func<WebhookDelivery, bool>> which, string reason, CancellationToken cancellationToken)
    {
        var count = await session
            .Query<WebhookDelivery>()
            .CountAsync(which, cancellationToken);
        if (count == 0) return;

        session
            .Patch(which)
            .Set(delivery => delivery.State, WebhookDeliveryState.GivenUp)
            .Set(delivery => delivery.Error, reason);

        Loss = new WebhookLoss(count, reason);
    }
}
