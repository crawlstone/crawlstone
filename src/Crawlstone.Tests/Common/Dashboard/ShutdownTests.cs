using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Crawlstone.Tests.Common.Dashboard;

// The dashboard's share of a drain: no new tab, and a page that says why
public sealed class ShutdownTests(PostgresServer server) : UnitTestBase, IAsyncLifetime
{
    private const string Page = "<title>Prices</title><main><p>All our prices, in one list.</p></main>";

    private readonly AppFixture _fixture = new(server);

    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private string _key = "";

    private IAlbaHost Host => _fixture.Host;

    private static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    public async ValueTask InitializeAsync()
    {
        await _fixture.InitializeAsync();

        var issued = await Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey("Shutdown"), Member, Ct);

        _key = issued.Secret.Reveal();
    }

    [Fact]
    public async Task Given_A_Stopping_Host_A_Tab_Gets_No_New_Circuit_And_A_Page_That_Waits_For_The_Next_Start()
    {
        // Arrange
        var running = await StartScrapeAsync("/api/v1/scrape");

        // Act
        var stop = Host.StopAsync(Ct);
        await StoppingAsync();
        var circuit = await PostAsync("/_blazor/negotiate?negotiateVersion=1", new { });
        var page = await GetAsync("/jobs");
        var script = await GetAsync("/js/restarting.js");
        _gate.SetResult();
        await running;
        await stop;

        // Assert
        var text = await page.ReadAsTextAsync();
        circuit.Context.Response.StatusCode.Should().Be(503);
        page.Context.Response.StatusCode.Should().Be(503);
        text.Should().Contain("Crawlstone is restarting");
        script.Context.Response.StatusCode.Should().Be(200);
    }

    // The page at `/`, or those named, whichever comes first
    private SiteHost HeldSite(params string[] paths)
    {
        var site = _fixture.Site.Host(TestSite.Loopback);
        var answer = SiteAnswers.Tells(_arrived, SiteAnswers.Held(_gate.Task, SiteAnswers.Html(Page)));

        foreach (var path in paths is [] ? ["/"] : paths)
        {
            site.Answer(path, answer);
        }

        return site;
    }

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
