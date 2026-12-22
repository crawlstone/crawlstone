using Flint.Features.ApiKeys;
using Flint.Features.Jobs;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Health;
using Flint.Infrastructure.Persistence;
using Flint.Tests.Infrastructure.Hosting.Support;
using Flint.Tests.Testing.Site;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace Flint.Tests.Infrastructure.Hosting;

public sealed class ShutdownTests(PostgresServer server) : UnitTestBase, IAsyncLifetime
{
    private const string Page = "<title>Prices</title><main><p>All our prices, in one list.</p></main>";

    private readonly StoppingFixture _fixture = new(server);

    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);

    // On their way to a worker, without a failure and without a start that never ended
    private const string Untouched =
        "select count(*) from mt_doc_jobpage where (data ->> 'State')::int = 1 "
        + "and data ->> 'ErrorCode' is null and (data ->> 'Starts')::int = 0";

    private string _key = "";

    private string _connectionString = "";

    private IAlbaHost Host => _fixture.Host;

    private static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    public async ValueTask InitializeAsync()
    {
        await _fixture.InitializeAsync();

        _connectionString = Host.Services
            .GetRequiredService<IConfiguration>()
            .GetConnectionString(PersistenceRegistration.ConnectionStringName)!;

        var issued = await Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey("Shutdown"), Member, Ct);

        _key = issued.Secret.Reveal();
    }

    [Fact]
    public async Task Given_A_Scrape_Under_Way_It_Is_Answered_Before_The_Host_Stops()
    {
        // Arrange
        var scrape = await StartScrapeAsync("/api/v1/scrape");

        // Act
        var stop = Host.StopAsync(Ct);
        await StoppingAsync();
        _gate.SetResult();
        var result = await scrape;
        await stop;

        // Assert
        var body = await result.ReadAsTextAsync();
        result.Context.Response.StatusCode.Should().Be(200);
        body.Should().Contain("All our prices");
    }

    [Theory]
    [InlineData("/api/v1/scrape", "\"code\":\"unavailable\"")]
    [InlineData("/v2/scrape", "\"code\":\"UNAVAILABLE\"")]
    public async Task Given_A_Stopping_Host_New_Work_Is_Answered_503(string route, string code)
    {
        // Arrange
        var running = await StartScrapeAsync("/api/v1/scrape");

        // Act
        var stop = Host.StopAsync(Ct);
        await StoppingAsync();
        var refused = await PostAsync(route, new { url = "https://example.com" });
        _gate.SetResult();
        await running;
        await stop;
        var logged = await ScalarAsync<string>(
            "select data ->> 'ErrorCode' from mt_doc_requestrecord where (data ->> 'Outcome')::int = 1");

        // Assert
        var body = await refused.ReadAsTextAsync();
        refused.Context.Response.StatusCode.Should().Be(503);
        refused.Context.Response.Headers.RetryAfter.ToString().Should().Be("10");
        body.Should().Contain(code);
        logged.Should().Be("unavailable");
    }

    [Fact]
    public async Task Given_A_Stopping_Host_It_Is_Alive_But_Not_Ready_And_Jobs_Can_Be_Read()
    {
        // Arrange
        var running = await StartScrapeAsync("/api/v1/scrape");

        // Act
        var stop = Host.StopAsync(Ct);
        await StoppingAsync();
        var live = await GetAsync(HealthRoutes.Live);
        var ready = await GetAsync(HealthRoutes.Ready);
        var jobs = await GetAsync("/api/v1/jobs");
        _gate.SetResult();
        await running;
        await stop;

        // Assert
        live.Context.Response.StatusCode.Should().Be(200);
        ready.Context.Response.StatusCode.Should().Be(503);
        jobs.Context.Response.StatusCode.Should().Be(200);
    }

    [Theory]
    [InlineData("/api/v1/scrape")]
    [InlineData("/v2/scrape")]
    public async Task Given_A_Scrape_That_Outlasts_The_Grace_Period_It_Is_Told_So_With_A_Status_Nobody_Repeats(
        string route)
    {
        // Arrange
        var scrape = await StartScrapeAsync(route);

        // Act
        await Host.StopAsync(Ct);
        var result = await scrape;

        // Assert
        var body = await result.ReadAsTextAsync();
        result.Context.Response.StatusCode.Should().Be(422);
        body.Should().Contain("Flint stopped while it worked on this request.");
    }

    [Fact]
    public async Task Given_A_Page_Of_A_Job_Under_Way_It_Is_Finished_Before_The_Host_Stops()
    {
        // Arrange
        var job = await StartJobAsync(HeldSite().Url("/"));
        await _arrived.Task.WaitAsync(Ct);

        // Act
        var stop = Host.StopAsync(Ct);
        await StoppingAsync();
        await GetAsync(HealthRoutes.Live);
        _gate.SetResult();
        await stop;
        var state = await StateOfPageAsync(job.Id);

        // Assert
        _fixture.Watcher.JobsUnderWay.Should().Be(0);
        state.Should().Be(JobPageState.Completed);
    }

    [Fact]
    public async Task Given_A_Page_That_Waits_For_Its_Turn_It_Is_Left_For_The_Next_Start()
    {
        // Arrange
        var site = HeldSite();
        await StartJobAsync(site.Url("/"), site.Url("/next"));
        await _arrived.Task.WaitAsync(Ct);

        // Act
        var stop = Host.StopAsync(Ct);
        await StoppingAsync();
        await GetAsync(HealthRoutes.Live);
        _gate.SetResult();
        await stop;
        var left = await ScalarAsync<long>(Untouched);

        // Assert
        left.Should().Be(1);
        site.Paths.Should().NotContain("/next");
    }

    [Fact]
    public async Task Given_A_Page_That_Outlasts_The_Grace_Period_It_Is_Left_For_The_Next_Start()
    {
        // Arrange
        await StartJobAsync(HeldSite().Url("/"));
        await _arrived.Task.WaitAsync(Ct);

        // Act
        await Host.StopAsync(Ct);
        var left = await ScalarAsync<long>(Untouched);

        // Assert
        left.Should().Be(1);
    }

    private async Task<JobPageState> StateOfPageAsync(Guid jobId) =>
        (JobPageState)await ScalarAsync<int>(
            $"select (data ->> 'State')::int from mt_doc_jobpage where data ->> 'JobId' = '{jobId}'");

    // On a connection of its own, since the host took its store with it
    private async Task<T> ScalarAsync<T>(string sql)
    {
        await using var database = NpgsqlDataSource.Create(_connectionString);
        await using var command = database.CreateCommand(sql);
        var value = await command.ExecuteScalarAsync(Ct);

        return (T)value!;
    }

    private Task<JobReference> StartJobAsync(params Uri[] urls)
    {
        var request = new BatchRequest { Urls = [.. urls.Select(url => url.AbsoluteUri)] };

        return Host.Services
            .GetRequiredService<JobStarter>()
            .StartBatchAsync(request, Member, key: null, Ct);
    }

    private SiteHost HeldSite() =>
        _fixture.Site
            .NewHost()
            .Answer("/", SiteAnswers.Tells(_arrived, SiteAnswers.Held(_gate.Task, SiteAnswers.Html(Page))));

    // Ends once the page is asked for
    private async Task<Task<IScenarioResult>> StartScrapeAsync(string route)
    {
        var scrape = PostAsync(route, new { url = HeldSite().Url("/") });
        await _arrived.Task.WaitAsync(Ct);

        return scrape;
    }

    private Task<IScenarioResult> PostAsync(string route, object body) =>
        Host.Scenario(scenario =>
        {
            scenario.Post.Json(body).ToUrl(route);
            scenario.WithRequestHeader("Authorization", $"Bearer {_key}");
            scenario.IgnoreStatusCode();
        });

    private Task<IScenarioResult> GetAsync(string route) =>
        Host.Scenario(scenario =>
        {
            scenario.Get.Url(route);
            scenario.WithRequestHeader("Authorization", $"Bearer {_key}");
            scenario.IgnoreStatusCode();
        });

    // Ends once the host has begun to stop
    private async Task StoppingAsync()
    {
        var begun = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var lifetime = Host.Services.GetRequiredService<IHostApplicationLifetime>();
        await using var registration = lifetime.ApplicationStopping.Register(begun.SetResult);
        await begun.Task.WaitAsync(Ct);
    }

    public ValueTask DisposeAsync() => _fixture.DisposeAsync();
}
