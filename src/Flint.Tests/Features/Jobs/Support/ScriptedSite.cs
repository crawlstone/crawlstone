using System.Collections.Concurrent;
using Flint.Features.Content;
using Flint.Features.Fetching;
using Flint.Features.Scraping;
using Flint.Infrastructure.Callers;

namespace Flint.Tests.Features.Jobs.Support;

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

    public string Host { get; } = host;

    public int MostAtOnce => _mostAtOnce;

    public IReadOnlyList<ScrapeRequest> Visits => [.. _visits];

    public IReadOnlyList<Caller> Callers => [.. _callers];

    public IReadOnlyList<string> Paths => [.. _visits.Select(visit => visit.Url.AbsolutePath)];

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
        ScrapeRequest request, Caller caller, CancellationToken cancellationToken)
    {
        _visits.Enqueue(request);
        _callers.Enqueue(caller);
        RaiseMostAtOnce(Interlocked.Increment(ref _open));

        try
        {
            // Lets the others of the window in before it answers
            await Task.Yield();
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
