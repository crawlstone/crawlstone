namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>The pages this instance works on, each of them once at a time, and how to stop those of a job.</summary>
public sealed class RunningPages
{
    private readonly Lock _changing = new();

    private readonly Dictionary<Guid, RunningPage> _pages = [];

    /// <summary>The jobs those pages belong to.</summary>
    public IReadOnlyCollection<Guid> Jobs
    {
        get
        {
            lock (_changing)
            {
                return [.. _pages.Values.Select(page => page.JobId).Distinct()];
            }
        }
    }

    /// <summary>
    /// The page until the result is disposed. A second message for it waits until the first is done with: it may be the
    /// page's next try, which is sent a moment before this one ends. Begin first and read the job's state then, or a
    /// cancel in between is missed.
    /// </summary>
    public async Task<RunningPage> BeginAsync(ScrapeJobPage message, CancellationToken cancellationToken)
    {
        while (true)
        {
            RunningPage earlier;

            lock (_changing)
            {
                if (!_pages.TryGetValue(message.PageId, out earlier!))
                {
                    var page = new RunningPage(this, message, cancellationToken);
                    _pages.Add(message.PageId, page);
                    return page;
                }
            }

            await earlier.Ended.WaitAsync(cancellationToken);
        }
    }

    public bool HasAny(Guid jobId)
    {
        lock (_changing)
        {
            return _pages.Values.Any(page => page.JobId == jobId);
        }
    }

    /// <summary>Stops every fetch of the job.</summary>
    public void Cancel(Guid jobId)
    {
        List<RunningPage> pages;

        lock (_changing)
        {
            pages = [.. _pages.Values.Where(page => page.JobId == jobId)];
        }

        foreach (var page in pages)
        {
            page.Cancel();
        }
    }

    internal void Remove(RunningPage page)
    {
        lock (_changing)
        {
            _pages.Remove(page.PageId);
        }
    }
}
