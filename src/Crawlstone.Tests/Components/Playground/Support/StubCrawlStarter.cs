using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Tests.Components.Playground.Support;

// Starts a crawl when the test says so, and notes who asked for what
public sealed class StubCrawlStarter : ICrawlStarter
{
    private readonly TaskCompletionSource<JobReference> _answer =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public List<(CrawlRequest Request, Caller Caller)> Asked { get; } = [];

    public Task Arrived => _arrived.Task;

    public void Start(Guid id) =>
        _answer.TrySetResult(new JobReference(id, JobKind.Crawl, JobStatus.Running, Url: null, InvalidUrls: []));

    public void Fail(Exception exception) => _answer.TrySetException(exception);

    public Task<JobReference> StartCrawlAsync(
        CrawlRequest request, Caller caller, JobStartKey? key, CancellationToken cancellationToken,
        JobFacade facade = JobFacade.Native)
    {
        lock (Asked) Asked.Add((request, caller));
        _arrived.TrySetResult();

        return _answer.Task;
    }
}
