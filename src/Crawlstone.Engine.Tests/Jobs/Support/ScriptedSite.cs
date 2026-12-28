using System.Collections.Concurrent;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Tests.Jobs.Support;

// A site whose pages answer as told, and what the engine asked of it
public sealed class ScriptedSite(string host)
{
    private readonly ConcurrentQueue<ScrapeRequest> _visits = new();

    private readonly ConcurrentQueue<Caller> _callers = new();

    private int _open;

    private int _mostAtOnce;

    // How the page answers, by its request and token; every page is there at first
    public Func<ScrapeRequest, CancellationToken, Task<ScrapeResult>> Answer { get; set; } =
        (request, _) => Task.FromResult(PageOf(request.Url));

    // How far the actions of a page come before it answers
    public Action<ActionProgress> Act { get; set; } = _ => { };

    public string Host { get; } = host;

    public int MostAtOnce => _mostAtOnce;

    public IReadOnlyList<ScrapeRequest> Visits => [.. _visits];

    public IReadOnlyList<Caller> Callers => [.. _callers];

    public IReadOnlyList<string> Paths => [.. _visits.Select(visit => visit.Url.AbsolutePath)];

    // Pages that link to others by path or whole address; one that isn't named has no links
    public ScriptedSite Links(params (string Path, string[] Targets)[] pages)
    {
        var targetsOf = pages.ToDictionary(page => page.Path, page => page.Targets);
        Answer = (request, _) => Task.FromResult(
            LinkingPage(request.Url, targetsOf.GetValueOrDefault(request.Url.PathAndQuery, [])));

        return this;
    }

    public static ScrapeResult LinkingPage(Uri url, params IEnumerable<string> targets) =>
        PageOf(url) with
        {
            DiscoveredLinks = [.. targets.Select(target => new Uri(url, target))]
        };

    public string Url(string path) => $"https://{Host}{path}";

    public string[] Urls(int count) => [.. Enumerable.Range(1, count).Select(number => Url($"/{number}"))];

    public static ScrapeResult PageOf(Uri url, string title = "Preisliste", string? markdown = null)
    {
        var metadata = new PageMetadata
        {
            Title = title
        };

        return new ScrapeResult
        {
            Id = Guid.CreateVersion7(DateTimeOffset.UnixEpoch),
            Url = url,
            FinalUrl = url,
            StatusCode = 200,
            Markdown = markdown ?? $"# {url.AbsolutePath}",
            Metadata = metadata,
            Fetch = new FetchInfo(FetchRung.Http, CacheStatus.Miss, null, TimeSpan.FromMilliseconds(12), [])
        };
    }

    public async Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, ActionProgress progress, CancellationToken cancellationToken)
    {
        _visits.Enqueue(request);
        _callers.Enqueue(caller);
        RaiseMostAtOnce(Interlocked.Increment(ref _open));

        try
        {
            // Lets the others of the window in before it answers
            await Task.Yield();
            Act(progress);
            return await Answer(request, cancellationToken);
        }
        finally
        {
            Interlocked.Decrement(ref _open);
        }
    }

    private void RaiseMostAtOnce(int open)
    {
        int most;

        do
        {
            most = _mostAtOnce;
        }
        while (open > most && Interlocked.CompareExchange(ref _mostAtOnce, open, most) != most);
    }
}
