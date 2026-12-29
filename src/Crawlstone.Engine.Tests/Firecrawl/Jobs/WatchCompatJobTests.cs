using System.Net.WebSockets;
using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Firecrawl.Jobs;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Microsoft.AspNetCore.TestHost;

namespace Crawlstone.Engine.Tests.Firecrawl.Jobs;

// The watcher of the JavaScript SDK sends its key as the subprotocol, since a browser lets it send no header
public class WatchCompatJobTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    private readonly HeldPages _second = new(expected: 1);

    private readonly HeldPages _third = new(expected: 1);

    [Theory]
    [InlineData(Crawls)]
    [InlineData(Batches)]
    public async Task Given_A_Job_That_Runs_Its_Documents_Come_As_They_Are_Done_Until_It_Closes(string route)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = SiteHoldingTwo();
        var body = new { url = site.Url("/1"), urls = site.Urls(3), sitemap = "skip", crawlEntireDomain = true };
        var id = await StartedAsync(route, body, key);
        await WaitForAsync(id, job => job is { Completed: 1, Total: 3 });

        // Act
        using var watcher = await WatchAsync($"{route}/{id}", key.Secret.Reveal());
        var first = await watcher.NextAsync(Ct);
        _second.Open();
        var second = await watcher.NextAsync(Ct);
        _third.Open();
        var rest = await watcher.RestAsync(Ct);

        // Assert
        watcher.Protocol.Should().Be(key.Secret.Reveal());
        watcher.Closed.Should().Be(WebSocketCloseStatus.NormalClosure);
        first!["type"]!.GetValue<string>().Should().Be("catchup");
        first["data"]!["status"]!.GetValue<string>().Should().Be("scraping");
        first["data"]!["completed"]!.GetValue<int>().Should().Be(1);
        SourcesOf(first).Should().Equal(site.Url("/1"));
        SourcesOf(second!).Should().Equal(site.Url("/2"));
        rest.Should().BeEmpty();
    }

    // The SDK reads the documents and the end by polling
    [Fact]
    public async Task Given_A_Job_That_Has_Ended_The_Socket_Closes_Cleanly_At_Once()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await EndedAsync(Batches, new { urls = NewSite().Urls(1) }, key);

        // Act
        using var watcher = await WatchAsync($"{Batches}/{id}", key.Secret.Reveal());
        var messages = await watcher.RestAsync(Ct);

        // Assert
        messages.Should().BeEmpty();
        watcher.Closed.Should().Be(WebSocketCloseStatus.NormalClosure);
    }

    [Fact]
    public async Task Given_A_Job_Of_Another_Key_There_Is_No_Socket()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        var id = await EndedAsync(Batches, new { urls = NewSite().Urls(1) }, key);

        // Act
        var watch = () => WatchAsync($"{Batches}/{id}", other.Secret.Reveal());

        // Assert
        await watch.Should().ThrowAsync<InvalidOperationException>().WithMessage("*404*");
    }

    [Theory]
    [InlineData("/v2/crawl/active")]
    [InlineData("/v2/crawl/{0}/errors")]
    [InlineData("/v2/batch/scrape/{0}/errors")]
    [InlineData("/v2/team/credit-usage")]
    [InlineData("/api/v1/jobs/{0}")]
    public async Task Given_Another_Path_A_Key_As_Subprotocol_Counts_For_Nothing(string path)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await EndedAsync(Crawls, new { url = NewSite().Url("/1"), sitemap = "skip" }, key);

        // Act
        var watch = () => WatchAsync(string.Format(path, id), key.Secret.Reveal());

        // Assert
        await watch.Should().ThrowAsync<InvalidOperationException>().WithMessage("*401*");
    }

    [Fact]
    public async Task Given_No_Socket_A_Key_As_Subprotocol_Counts_For_Nothing()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await EndedAsync(Batches, new { urls = NewSite().Urls(1) }, key);

        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url($"{Batches}/{id}");
            scenario.WithRequestHeader("Sec-WebSocket-Protocol", key.Secret.Reveal());
            scenario.StatusCodeShouldBe(401);
        });
    }

    [Fact]
    public async Task Given_A_Key_With_All_Its_Sockets_Open_One_More_Closes_Cleanly_Without_A_Message()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await StartedAsync(Batches, new { urls = HeldSite().Urls(1) }, key);
        var open = new List<JobWatcher>();

        for (var i = 0; i < SocketPlaces.MostPerKey; i++)
        {
            var watcher = await WatchAsync($"{Batches}/{id}", key.Secret.Reveal());
            open.Add(watcher);
            await watcher.NextAsync(Ct);
        }

        // Act
        using var oneMore = await WatchAsync($"{Batches}/{id}", key.Secret.Reveal());
        var messages = await oneMore.RestAsync(Ct);
        open.ForEach(watcher => watcher.Dispose());

        // Assert
        messages.Should().BeEmpty();
        oneMore.Closed.Should().Be(WebSocketCloseStatus.NormalClosure);
    }

    [Fact]
    public async Task Given_A_Key_Whose_Sockets_Have_Closed_There_Is_Room_For_Others()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var ended = await EndedAsync(Batches, new { urls = NewSite().Urls(1) }, key);
        var running = await StartedAsync(Batches, new { urls = HeldSite().Urls(1) }, key);

        for (var i = 0; i < SocketPlaces.MostPerKey; i++)
        {
            using var watcher = await WatchAsync($"{Batches}/{ended}", key.Secret.Reveal());
            await watcher.RestAsync(Ct);
        }

        // Act
        using var next = await WatchAsync($"{Batches}/{running}", key.Secret.Reveal());
        var message = await next.NextAsync(Ct);

        // Assert
        message.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_A_Key_That_Is_Revoked_Meanwhile_The_Socket_Closes()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await StartedAsync(Batches, new { urls = HeldSite().Urls(1) }, key);
        using var watcher = await WatchAsync($"{Batches}/{id}", key.Secret.Reveal());
        await watcher.NextAsync(Ct);

        // Act
        await RevokeAsync(key);
        var messages = await watcher.RestAsync(Ct);

        // Assert
        messages.Should().BeEmpty();
        watcher.Closed.Should().Be(WebSocketCloseStatus.NormalClosure);
    }

    // Its second and third page come once the test opens their gates
    private ScriptedSite SiteHoldingTwo()
    {
        var site = NewSite();
        site.Answer = (request, ct) => request.Url.AbsolutePath switch
        {
            "/2" => _second.AnswerAsync(request, ct),
            "/3" => _third.AnswerAsync(request, ct),
            _ => Task.FromResult(ScriptedSite.LinkingPage(request.Url, "/2", "/3"))
        };

        return site;
    }

    private async Task<JobWatcher> WatchAsync(string path, string protocol)
    {
        var client = Host.GetTestServer().CreateWebSocketClient();
        client.SubProtocols.Add(protocol);
        var socket = await client.ConnectAsync(new Uri($"ws://localhost{path}"), Ct);

        return new JobWatcher(socket);
    }

    private async Task RevokeAsync(IssuedApiKey issued)
    {
        await using var session = NewSession();
        var key = await session.LoadAsync<ApiKey>(issued.Id, Ct);
        await Service<ApiKeyAdministration>().RevokeAsync(key!, Member, Ct);
    }

    private static IEnumerable<string> SourcesOf(JsonNode message) =>
        message["data"]!["data"]!.AsArray().Select(SourceOf);
}
