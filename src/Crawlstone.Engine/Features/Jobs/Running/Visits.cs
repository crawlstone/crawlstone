using Crawlstone.Engine.Features.Extraction.Places;
using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>What a job waits for before it asks a site for anything: the turn at the host, where that
/// is slow a place among those, then a worker.</summary>
internal sealed class Visits(HostPace pace, SlowShare share, PageSlots slots, ModelRoom room, PageStarts starts)
{
    /// <summary>
    /// Never enter while another visit lasts: it may be the one this one waits for. `isAlone` is for a page that may
    /// have ended Crawlstone: no other runs beside it for a while.
    /// </summary>
    public async Task<Visit> EnterAsync(
        PageWork work, Uri url, RequestOptions request, bool isAlone, CancellationToken cancellationToken)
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

    /// <summary>The same for a page a language model is to read, once there is room for one more of them.</summary>
    public async Task<Visit> EnterForModelAsync(
        PageWork work, Uri url, RequestOptions request, bool isAlone, CancellationToken cancellationToken)
    {
        while (true)
        {
            var visit = await TryEnterForModelAsync(work, url, request, isAlone, cancellationToken);
            if (visit is not null) return visit;

            await room.WaitForSlowHostAsync(cancellationToken);
        }
    }

    // Null when the turn at a slow host came while there was no room: other pages of that host need no model
    private async Task<Visit?> TryEnterForModelAsync(
        PageWork work, Uri url, RequestOptions request, bool isAlone, CancellationToken cancellationToken)
    {
        var visit = new Visit(work.Page.Id, starts);

        try
        {
            await WaitForHostAsync(visit, url, request, isAlone, cancellationToken);

            // There are no more such pages than there were workers when Crawlstone ended
            if (isAlone) visit.Room = room.EnterAnyway();
            else if (visit.HasTurn) visit.Room = room.TryEnterFromSlowHost();
            else visit.Room = await room.EnterAsync(cancellationToken);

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
        Visit visit, Uri url, RequestOptions request, bool isAlone, CancellationToken cancellationToken)
    {
        if (isAlone) visit.Alone = await slots.ReserveAloneAsync(cancellationToken);
        visit.Turn = await pace.EnterAsync(url, request, cancellationToken);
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
