using System.Text.Json.Nodes;
using Crawlstone.Engine.Firecrawl.Jobs;
using Crawlstone.Engine.Firecrawl.Options;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Firecrawl.Jobs;

public class CompatWebhookTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    private const string FailedPage =
        """
        [{ "metadata": { "sourceURL": "{url}" } }]
        """;

    [Fact]
    public async Task Tells_Of_A_Batch_As_Firecrawl_Does()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var receiver = NewReceiver();
        var site = NewSite();
        site.Answer = receiver.AfterItsEvents(FailOn("/2", ErrorCode.TlsFailed));
        var webhook = new
        {
            url = receiver.Url,
            headers = new Dictionary<string, string>
            {
                ["Authorization"] = Job.Secret,
                ["content-type"] = "text/plain"
            },
            metadata = new { order = "a-1", count = 3, isTest = true, page = new { size = 2 } }
        };

        // Act
        var id = await StartedAsync(Batches, new { urls = site.Urls(2), maxConcurrency = 1, webhook }, key);
        var received = await receiver.WaitForAsync(4, Ct);
        var (first, second) = (received[1].Json, received[2].Json);
        var failed = JsonNode.Parse(FailedPage.Replace("{url}", site.Url("/2")));

        // Assert
        receiver.Types.Should().Equal(
            "batch_scrape.started", "batch_scrape.page", "batch_scrape.page", "batch_scrape.completed");
        received.Should().OnlyContain(sent => sent.Id == id.ToString());
        received.Should().OnlyContain(sent => sent.Headers["Authorization"] == Job.Secret);
        received.Should().OnlyContain(sent => sent.Headers.ContainsKey("X-Firecrawl-Signature"));
        received.Should().OnlyContain(sent => sent.Json["metadata"]!["order"]!.GetValue<string>() == "a-1");
        received.Should().OnlyContain(sent => sent.Json["metadata"]!["count"]!.GetValue<string>() == "3");
        received.Should().OnlyContain(sent => sent.Json["metadata"]!["isTest"]!.GetValue<string>() == "true");
        received.Should().OnlyContain(sent => sent.Json["metadata"]!["page"]!.GetValue<string>() == "{\"size\":2}");
        received.Should().OnlyContain(sent => sent.Headers["Content-Type"].StartsWith("application/json"));

        first["success"]!.GetValue<bool>().Should().BeTrue();
        first["error"].Should().BeNull();
        first["data"]![0]!["markdown"]!.GetValue<string>().Should().Be("# /1");
        SourceOf(first["data"]![0]).Should().Be(site.Url("/1"));

        second["success"]!.GetValue<bool>().Should().BeFalse();
        second["error"]!.GetValue<string>().Should().Be("Broken on purpose.");
        JsonNode.DeepEquals(second["data"], failed).Should().BeTrue(second.ToJsonString());

        received[3].Json["success"]!.GetValue<bool>().Should().BeTrue();
        received[3].Json["data"]!.AsArray().Should().BeEmpty();
    }

    [Fact]
    public async Task Given_An_Address_Alone_It_Gets_Every_Event_Of_A_Crawl()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var receiver = NewReceiver();
        var body = new { url = NewSite().Url("/"), sitemap = "skip", webhook = receiver.Url };

        // Act
        await StartedAsync(Crawls, body, key);
        await receiver.WaitForAsync(3, Ct);

        // Assert
        receiver.Types.Should().Equal("crawl.started", "crawl.page", "crawl.completed");
    }

    [Fact]
    public async Task Given_A_Crawl_That_Fails_Its_End_Is_Completed_Too()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var receiver = NewReceiver();
        var site = NewSite();
        site.Answer = FailOn("/", ErrorCode.TlsFailed);
        var webhook = new { url = receiver.Url, events = new[] { "completed" } };

        // Act
        await StartedAsync(Crawls, new { url = site.Url("/"), sitemap = "skip", webhook }, key);
        var received = await receiver.WaitForAsync(1, Ct);

        // Assert
        receiver.Types.Should().Equal("crawl.completed");
        received[0].Json["success"]!.GetValue<bool>().Should().BeTrue();
        received[0].Json["error"].Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Batch_That_Is_Cancelled_Its_End_Is_Completed_Too()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var receiver = NewReceiver();
        var id = await StartedAsync(Batches, new { urls = HeldSite().Urls(1), webhook = receiver.Url }, key);
        await receiver.WaitForAsync(1, Ct);

        // Act
        await DeleteAsync($"{Batches}/{id}", key);
        await receiver.WaitForAsync(2, Ct);

        // Assert
        receiver.Types.Should().Equal("batch_scrape.started", "batch_scrape.completed");
    }

    [Fact]
    public async Task Given_A_Cancel_While_Events_Wait_Only_The_End_Is_Still_Sent()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.InTurn(SiteAnswers.Status(500), SiteAnswers.Status(204));
        var id = await StartedAsync(Batches, new { urls = HeldSite().Urls(1), webhook = receiver.Url }, key);
        await WaitForDeliveriesAsync(id, all => all[0].Tries == 1);

        // Act
        await DeleteAsync($"{Batches}/{id}", key);
        var deliveries = await WaitForDeliveriesAsync(id, AreDone);
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1) + WebhookSender.Interval);

        // Assert
        receiver.Types.Should().Equal("batch_scrape.started", "batch_scrape.completed");
        deliveries.Select(delivery => delivery.State).Should().Equal(
            WebhookDeliveryState.GivenUp, WebhookDeliveryState.Delivered);
    }

    [Fact]
    public async Task Given_Chosen_Events_The_Others_Stay_Out()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var receiver = NewReceiver();
        var webhook = new { url = receiver.Url, events = new[] { "completed" } };

        // Act
        await StartedAsync(Batches, new { urls = NewSite().Urls(2), webhook }, key);
        await receiver.WaitForAsync(1, Ct);

        // Assert
        receiver.Types.Should().Equal("batch_scrape.completed");
    }

    private static bool AreDone(IReadOnlyList<WebhookDelivery> deliveries) =>
        deliveries.Count == 2 && deliveries.All(delivery => delivery.State is not WebhookDeliveryState.Pending);

    [Theory]
    [InlineData("", "/files/abc", true)]
    [InlineData("https://crawlstone.example/", "https://crawlstone.example/files/abc", false)]
    public void Given_A_Screenshot_Its_Link_Starts_With_The_Public_Address(
        string publicUrl, string expected, bool isWarned)
    {
        // Arrange
        var options = new PublicAddressOptions
        {
            PublicUrl = publicUrl
        };
        var url = new Uri("https://shop.example/a");
        var page = new JobPageResult
        {
            Id = AggregateId,
            Url = url,
            State = JobPageState.Completed
        };
        var result = ScriptedSite.PageOf(url) with
        {
            Screenshot = new BlobLink("/files/abc", Fixture.Clock.GetUtcNow())
        };

        // Act
        var documents = new CompatWebhookDocuments(new PublicAddress(Options.Create(options)));
        var document = (CompatDocument)documents.Of(page, result);

        // Assert
        document.Screenshot.Should().Be(expected);
        (document.Warning is not null).Should().Be(isWarned);
    }
}
