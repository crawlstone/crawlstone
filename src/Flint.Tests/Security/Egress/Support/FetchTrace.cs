using System.Collections.Concurrent;
using System.Diagnostics;

namespace Flint.Tests.Security.Egress.Support;

// Every fetch that got past the first check of its address, with why it failed. It tells of a fetch whose failure
// nobody reports, and of one whose target would not have answered anyway
public sealed class FetchTrace : IDisposable
{
    private readonly ConcurrentQueue<System.Diagnostics.Activity> _fetches = new();

    private readonly ActivityListener _listener;

    public FetchTrace()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Flint.Fetching",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = _fetches.Enqueue
        };

        ActivitySource.AddActivityListener(_listener);
    }

    // The spans are those of the whole process, so the path has to be the test's own
    public IReadOnlyList<string> OutcomesOf(IEnumerable<Uri> urls)
    {
        var paths = urls.Select(url => url.AbsolutePath).ToHashSet();

        return
        [
            .. _fetches
                .Where(fetch => fetch.GetTagItem("url.path") is string path && paths.Contains(path))
                .Select(fetch => fetch.StatusDescription ?? "")
        ];
    }

    public void Dispose() => _listener.Dispose();
}
