using Flint.Features.Fetching;

namespace Flint.Features.Jobs.Running;

/// <summary>What a job waits for before it asks a site for anything: the turn at the host, where that
/// is slow a place among those, then a worker.</summary>
internal sealed class Visits(HostPace pace, SlowShare share, PageSlots slots, PageStarts starts)
{
    /// <summary>
    /// Never enter while another visit lasts: it may be the one this one waits for. `isAlone` is for a page that may
    /// have ended Flint: no other runs beside it for a while.
    /// </summary>
    public async Task<Visit> EnterAsync(
        PageWork work, Uri url, RequestOptions request, bool isAlone, CancellationToken cancellationToken)
    {
        var visit = new Visit(work.Page.Id, starts);

        try
        {
            // Everyone waits in this order, so nobody holds what the one ahead waits for
            if (isAlone) visit.Alone = await slots.ReserveAloneAsync(cancellationToken);
            visit.Turn = await pace.EnterAsync(url, request, cancellationToken);
            if (visit.HasTurn) visit.Share = await share.EnterAsync(cancellationToken);

            visit.Slot = isAlone
                ? await slots.EnterAloneAsync(cancellationToken)
                : await slots.EnterAsync(cancellationToken);

            await visit.CountAsync(cancellationToken);

            return visit;
        }
        catch
        {
            await visit.DisposeAsync();
            throw;
        }
    }
}
