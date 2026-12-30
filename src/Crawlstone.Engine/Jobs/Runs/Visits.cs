using Crawlstone.Engine.Extraction.Places;
using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Jobs.Runs;

// The order: turn at the host, a place among the slow ones, then a worker
internal sealed class Visits(HostPace pace, SlowShare share, PageSlots slots, ModelRoom room, PageStarts starts)
{
    // Never enter during another visit, which this may wait for; isAlone: for a page that may have ended Crawlstone
    public async Task<Visit> EnterAsync(
        PageWork work, Uri? url, RequestOptions request, bool isAlone, CancellationToken cancellationToken)
    {
        var visit = new Visit(work.Page.Id, starts);

        try
        {
            await WaitForHostAsync(visit, url, request, isAlone, cancellationToken);
            await WaitForWorkerAsync(visit, isAlone, cancellationToken);

            return visit;
        }
        catch
        {
            await visit.DisposeAsync();
            throw;
        }
    }

    // The same for a page a language model is to read, once there is room for one more of them
    public async Task<Visit> EnterForModelAsync(
        PageWork work, Uri? url, RequestOptions request, bool isAlone, CancellationToken cancellationToken)
    {
        while (true)
        {
            var visit = await TryEnterForModelAsync(work, url, request, isAlone, cancellationToken);
            if (visit is not null) return visit;

            await room.WaitForSlowHostAsync(work.ModelOwner, cancellationToken);
        }
    }

    // Null when the turn at a slow host came while there was no room: other pages of that host need no model
    private async Task<Visit?> TryEnterForModelAsync(
        PageWork work, Uri? url, RequestOptions request, bool isAlone, CancellationToken cancellationToken)
    {
        var visit = new Visit(work.Page.Id, starts);

        try
        {
            await WaitForHostAsync(visit, url, request, isAlone, cancellationToken);

            // There are no more such pages than there were workers when Crawlstone ended
            if (isAlone) visit.Room = room.EnterAnyway();
            else if (visit.HasTurn) visit.Room = room.TryEnterFromSlowHost(work.ModelOwner);
            else visit.Room = await room.EnterAsync(work.ModelOwner, cancellationToken);

            if (visit.HasRoom)
            {
                await WaitForWorkerAsync(visit, isAlone, cancellationToken);
                return visit;
            }
        }
        catch
        {
            await visit.DisposeAsync();
            throw;
        }

        // Or each page that finds no room would keep the others from the host for a gap
        visit.LeaveHostUnused();
        await visit.DisposeAsync();
        return null;
    }

    // Everyone waits in this order, so nobody holds what the one ahead waits for
    private async Task WaitForHostAsync(
        Visit visit, Uri? url, RequestOptions request, bool isAlone, CancellationToken cancellationToken)
    {
        if (isAlone) visit.Alone = await slots.ReserveAloneAsync(cancellationToken);

        // Without one the cache alone answers, and even the robots.txt would tell the site
        if (url is not null) visit.Turn = await pace.EnterAsync(url, request, cancellationToken);
    }

    private async Task WaitForWorkerAsync(Visit visit, bool isAlone, CancellationToken cancellationToken)
    {
        if (visit.HasTurn) visit.Share = await share.EnterAsync(cancellationToken);

        visit.Slot = isAlone
            ? await slots.EnterAloneAsync(cancellationToken)
            : await slots.EnterAsync(cancellationToken);

        await visit.CountAsync(cancellationToken);
    }
}
