using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Tests.Components.Playground.Support;

// Answers when the test says so, and notes who asked for what
public sealed class StubScraper : IScraper
{
    private readonly TaskCompletionSource<ScrapeResult> _answer =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public List<(ScrapeRequest Request, Caller Caller)> Asked { get; } = [];

    public Task Arrived => _arrived.Task;

    public Task Cancelled => _cancelled.Task;

    // Goes on after a cancel, as a scrape near its end does
    public bool IsDeaf { get; set; }

    public void Answer(ScrapeResult result) => _answer.TrySetResult(result);

    public void Fail(Exception exception) => _answer.TrySetException(exception);

    public async Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, ActionProgress progress, IScrapeSteps? steps,
        CancellationToken cancellationToken)
    {
        lock (Asked) Asked.Add((request, caller));
        _arrived.TrySetResult();

        try
        {
            return await _answer.Task.WaitAsync(IsDeaf ? CancellationToken.None : cancellationToken);
        }
        catch (OperationCanceledException)
        {
            _cancelled.TrySetResult();
            throw;
        }
    }
}
