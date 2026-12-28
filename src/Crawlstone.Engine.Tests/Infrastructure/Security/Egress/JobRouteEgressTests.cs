using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Jobs.Endpoints;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Infrastructure.Security.Egress.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Security;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Egress;

// Every route that starts a job, Crawlstone's own and those of Firecrawl
public class JobRouteEgressTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    public static TheoryData<string, string> Webhooks { get; } = new()
    {
        { PostCrawlEndpoint.Route, """{ "url": "https://a.test", "webhook": { "url": "INSIDE" } }""" },
        { PostBatchEndpoint.Route, """{ "urls": ["https://a.test"], "webhook": { "url": "INSIDE" } }""" },
        { Crawls, """{ "url": "https://a.test", "webhook": { "url": "INSIDE" } }""" },
        { Crawls, """{ "url": "https://a.test", "webhook": "INSIDE" }""" },
        { Batches, """{ "urls": ["https://a.test"], "webhook": { "url": "INSIDE" } }""" },
        { Batches, """{ "urls": ["https://a.test"], "webhook": "INSIDE" }""" }
    };

    [Theory]
    [MemberData(nameof(Webhooks))]
    public async Task Given_A_Webhook_Inside_The_Network_No_Job_Starts(string route, string body)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var inside = Fixture.Site.AllInside("webhook");

        // Act
        var answers = await RefusedAsync(route, body, inside, key);
        var jobs = await Reader.ListAsync(new JobFilter(), CallerOf(key), Ct);

        // Assert
        jobs.Items.Should().BeEmpty();
        answers.Should().HaveCount(RefusedHosts.All.Count);
        answers.Should().OnlyContain(answer => answer.Contains("blocked_address", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Given_A_Batch_Of_Firecrawls_Inside_The_Network_Every_Page_Is_Told_As_Blocked()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        var key = await IssueKeyAsync(Job.KeyName);
        var direct = Fixture.Site.AllInside("compat");
        var redirected = host.RedirectingTo(Fixture.Site.AllInside("compat"));
        var urls = direct.Concat(redirected).Select(url => url.AbsoluteUri).ToArray();

        // Act
        var id = await EndedAsync(Batches, new { urls }, key);
        var codes = await CodesAsync($"{Batches}/{id}/errors", key);

        // Assert
        codes.Should().HaveCount(urls.Length);
        codes.Should().OnlyContain(code => code == "BLOCKED_ADDRESS");
        Fixture.Site.Reached("compat").Should().BeEmpty();
        host.PathsIn("to").Should().HaveCount(redirected.Count);
    }

    [Fact]
    public async Task Given_A_Crawl_Of_Firecrawls_That_Starts_Inside_The_Network_Its_Page_Is_Told_As_Blocked()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var inside = Fixture.Site.InsideAt("127.0.0.1", "compat-start");

        // Act
        var id = await EndedAsync(Crawls, new { url = inside }, key);
        var codes = await CodesAsync($"{Crawls}/{id}/errors", key);

        // Assert
        codes.Should().Equal("BLOCKED_ADDRESS");
        Fixture.Site.IsReached(inside).Should().BeFalse();
    }

    private async Task<IReadOnlyList<string>> RefusedAsync(
        string route, string body, IReadOnlyList<Uri> insides, IssuedApiKey key)
    {
        var answers = new List<string>();

        foreach (var inside in insides)
        {
            var sent = JsonNode.Parse(body.Replace("INSIDE", inside.OriginalString))!;
            var result = await StartAsync(route, sent, key, 400);
            answers.Add(result.ReadAsText());
        }

        return answers;
    }

    private async Task<IReadOnlyList<string>> CodesAsync(string url, IssuedApiKey key)
    {
        var result = await GetAsync(url, key);

        return [.. Body(result)["errors"]!.AsArray().Select(error => error!["code"]!.GetValue<string>())];
    }
}
