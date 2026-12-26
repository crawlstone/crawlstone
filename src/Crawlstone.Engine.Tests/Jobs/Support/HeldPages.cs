using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Jobs.Support;

// Pages that come once the gate opens, and a signal when enough of them are asked for
public sealed class HeldPages(int expected)
{
    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _left = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _count;

    private int _cancelled;

    public Task Arrived => _arrived.Task;

    // Every one of them was cancelled
    public Task Left => _left.Task;

    public void Open() => _gate.TrySetResult();

    // The same for a page of the real test site
    public RequestDelegate Held(RequestDelegate answer) =>
        context =>
        {
            Arrive();
            return SiteAnswers.Held(_gate.Task, answer)(context);
        };

    public async Task<ScrapeResult> AnswerAsync(ScrapeRequest request, CancellationToken cancellationToken)
    {
        Arrive();

        try
        {
            await _gate.Task.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            if (Interlocked.Increment(ref _cancelled) == expected) _left.TrySetResult();
            throw;
        }

        return ScriptedSite.PageOf(request.Url);
    }

    private void Arrive()
    {
        if (Interlocked.Increment(ref _count) == expected) _arrived.TrySetResult();
    }
}
