using Flint.Features.Fetching;

namespace Flint.Features.Jobs.Running;

/// <summary>What a job waits for before it asks a site for anything: the turn at the host, then a worker.</summary>
internal sealed class Visits(HostPace pace, PageSlots slots)
{
    /// <summary>Never enter while another visit lasts: it may be the one this one waits for.</summary>
    public async Task<Visit> EnterAsync(
        PageWork work, Uri url, RequestOptions request, CancellationToken cancellationToken)
    {
        // The turn first, or a few slow hosts would keep every worker
        var turn = await pace.EnterAsync(url, request, cancellationToken);

        try
        {
            var slot = work.IsSuspect
                ? await slots.EnterAloneAsync(cancellationToken)
                : await slots.EnterAsync(cancellationToken);

            return new Visit(turn, slot);
        }
        catch
        {
            turn?.Dispose();
            throw;
        }
    }
}
