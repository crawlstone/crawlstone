using System.Collections.Concurrent;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Critterstack.Nodes;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Tests.Infrastructure.Critterstack.Nodes.Support;
using Crawlstone.Tests.Testing.Site;
using Marten;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Infrastructure.Critterstack.Nodes;

// Two or three of the real app on one database, since only a process of its own can die without a word
public sealed class DeadNodesTests(PostgresServer server) : UnitTestBase, IAsyncLifetime
{
    private const int Pages = 12;

    // Far below the minute after which Wolverine gives a node up, and far above the seconds it takes
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(40);

    private readonly AppFixture _fixture = new(server);

    // Theirs alone, with what the killed ones leave
    private readonly DirectoryInfo _temporary = Directory.CreateTempSubdirectory("crawlstone-dead-");

    private readonly ConcurrentBag<CrawlstoneProcess> _processes = [];

    private readonly ConcurrentDictionary<string, TaskCompletionSource> _arrivals = new();

    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private DocumentStore _store = null!;

    private string _connectionString = "";

    private string _key = "";

    // One for the only database
    private string FolderOfNodes =>
        Directory
            .GetDirectories(Path.Combine(_temporary.FullName, "crawlstone-nodes"))
            .Single();

    private SiteHost Site => _fixture.Site.Host("127.0.0.1");

    // The host of the fixture makes the database and a key, and is gone before the first process starts
    public async ValueTask InitializeAsync()
    {
        await _fixture.InitializeAsync();
        var services = _fixture.Host.Services;

        _connectionString = services
            .GetRequiredService<IConfiguration>()
            .GetValue<string>(PersistenceConfiguration.ConnectionStringKey)!;

        var issued = await services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey("Nodes"), new Caller(CallerKind.User, null, "Anna Gruber"), Ct);

        _key = issued.Secret.Reveal();
        _store = DocumentStore.For(_connectionString);
        await _fixture.Host.StopAsync(Ct);
    }

    [Fact]
    public async Task Given_A_Killed_Node_Its_Job_Goes_On_Elsewhere_And_The_Pages_Of_A_Live_One_Stay()
    {
        // Arrange
        var killed = await StartAsync();
        var living = await StartAsync();
        var own = await living.StartBatchAsync(HeldPages("own"), Ct);
        var orphaned = await killed.StartBatchAsync(HeldPages("orphaned"), Ct);
        await Task.WhenAll(VisitedAsync("own"), VisitedAsync("orphaned"));

        // Act
        await killed.KillAsync(Ct);
        _gate.SetResult();
        var ends = await EndsWithinAsync(Soon, own, orphaned);

        // Assert
        ends.Should().OnlyContain(end => end.Completed == Pages && end.Failed == 0);
        VisitsOf("own").Should().HaveCount(Pages);
        VisitsOf("own").Should().OnlyHaveUniqueItems();
        VisitsOf("orphaned").Distinct().Should().HaveCount(Pages);
    }

    [Fact]
    public async Task Given_The_Only_Node_Is_Killed_Its_Next_Start_Ends_The_Job_Once()
    {
        // Arrange
        var killed = await StartAsync();
        var id = await killed.StartBatchAsync(HeldPages("restarted"), Ct);
        await VisitedAsync("restarted");

        // Act
        await killed.KillAsync(Ct);
        _gate.SetResult();
        await StartAsync();
        var ends = await EndsWithinAsync(Soon, id);
        var events = await EventsOfAsync(id);

        // Assert
        ends.Should().ContainSingle(end => end.Completed == Pages && end.Failed == 0);
        events.Should().Equal(typeof(JobStarted), typeof(JobCompleted));
    }

    [Fact]
    public async Task Given_A_Paused_Node_Nothing_Proves_It_Dead_Until_It_Is_Killed()
    {
        // Arrange
        var node = await StartAsync();

        // Act
        await node.PauseAsync(Ct);
        var paused = NodeLocks.TakeLeftBehind(FolderOfNodes).ToList();
        await node.KillAsync(Ct);
        using var dead = NodeLocks.TakeLeftBehind(FolderOfNodes).Single();

        // Assert
        paused.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_File_System_Without_Locks_No_File_Pretends_To_Prove_Anything()
    {
        // Act
        var node = await StartAsync(hasLocks: false);
        var files = Directory.GetFiles(FolderOfNodes);

        // Assert
        files.Should().BeEmpty();
        node.Log.Should().Contain("knows no locks");
    }

    private async Task<CrawlstoneProcess> StartAsync(bool hasLocks = true)
    {
        var process = await CrawlstoneProcess.StartAsync(_connectionString, _key, Site, _temporary, hasLocks, Ct);
        _processes.Add(process);

        return process;
    }

    // None is answered before the gate opens
    private List<Uri> HeldPages(string batch)
    {
        var paths = Enumerable
            .Range(1, Pages)
            .Select(number => $"/{batch}/{number}")
            .ToList();

        foreach (var path in paths)
        {
            Site.Answer(path, context => AnswerAsync(context, batch));
        }

        return [.. paths.Select(Site.Url)];
    }

    private async Task AnswerAsync(HttpContext context, string batch)
    {
        ArrivalOf(batch).TrySetResult();
        await _gate.Task.WaitAsync(context.RequestAborted);
        await SiteAnswers.Html($"<title>Page</title><main><p>{context.Request.Path} has a text.</p></main>")(context);
    }

    private Task VisitedAsync(string batch) =>
        ArrivalOf(batch).Task.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

    private TaskCompletionSource ArrivalOf(string batch) =>
        _arrivals.GetOrAdd(batch, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));

    private List<string> VisitsOf(string batch) =>
    [
        .. Site.Paths.Where(path => path.StartsWith($"/{batch}/", StringComparison.Ordinal))
    ];

    // In the database, the only place where all processes tell of it
    private async Task<IReadOnlyList<JobProgress>> EndsWithinAsync(TimeSpan limit, params Guid[] ids)
    {
        using var over = new CancellationTokenSource(limit, TimeProvider.System);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(over.Token, Ct);
        await using var session = _store.QuerySession();

        while (true)
        {
            var jobs = await session
                .Query<JobProgress>()
                .Where(job => job.Id.IsOneOf(ids))
                .ToListAsync(ending.Token);

            if (jobs.All(job => job.Status != JobStatus.Running)) return jobs;

            await session.QueryAsync<string>("select pg_sleep(0.1)::text", ending.Token);
        }
    }

    private async Task<IReadOnlyList<Type>> EventsOfAsync(Guid id)
    {
        await using var session = _store.QuerySession();
        var events = await session.Events.FetchStreamAsync(id, token: Ct);

        return [.. events.Select(recorded => recorded.EventType)];
    }

    public async ValueTask DisposeAsync()
    {
        _gate.TrySetResult();

        foreach (var process in _processes)
        {
            await process.DisposeAsync();
        }

        _store.Dispose();
        await _fixture.DisposeAsync();
        _temporary.Delete(recursive: true);
    }
}
