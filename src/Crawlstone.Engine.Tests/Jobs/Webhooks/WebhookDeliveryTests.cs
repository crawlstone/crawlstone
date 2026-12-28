using System.Net;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Jobs.Webhooks;

public class WebhookDeliveryTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    // Past the first retry, and a look of the sender on top
    private static readonly TimeSpan PastFirstRetry = TimeSpan.FromMinutes(1) + WebhookSender.Interval;

    private string MainSecret => Service<IOptionsMonitor<WebhooksOptions>>().CurrentValue.SigningSecret;

    [Fact]
    public async Task Tells_Of_The_Start_Each_Page_And_The_End_In_Order()
    {
        // Arrange
        var receiver = NewReceiver();
        var site = NewSite();
        site.Answer = receiver.AfterItsEvents(FailOn("/2"));

        // Act
        var id = await StartAsync(OneByOne(receiver.Webhook, site.Urls(3)));
        var received = await receiver.WaitForAsync(5, Ct);
        var pages = await PagesOfAsync(id);

        // Assert
        receiver.Types.Should().Equal("job.started", "job.page", "job.page", "job.page", "job.completed");
        received.Should().OnlyContain(webhook => webhook.Json["jobId"]!.GetValue<Guid>() == id);
        received.Should().OnlyContain(webhook => webhook.Json["kind"]!.GetValue<string>() == "batch");
        received[0].Json["job"]!["status"]!.GetValue<string>().Should().Be("running");
        received[0].Json["job"]!["completed"]!.GetValue<int>().Should().Be(0);
        received[0].Json["job"]!["total"]!.GetValue<int>().Should().Be(3);
        received[2].Json["page"]!["id"]!.GetValue<Guid>().Should().Be(pages[1].Id);
        received[2].Json["page"]!["state"]!.GetValue<string>().Should().Be("failed");
        received[4].Json["job"]!["status"]!.GetValue<string>().Should().Be("completed");
        received[4].Json["job"]!["completed"]!.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public async Task Signs_The_Body_And_Sends_The_Headers_And_Metadata_Of_The_Caller()
    {
        // Arrange
        var receiver = NewReceiver();
        var secret = Service<IOptionsMonitor<WebhooksOptions>>().CurrentValue.SigningSecret;
        var webhook = receiver.Webhook with
        {
            Headers = new Dictionary<string, string> { ["Authorization"] = Job.Secret },
            Metadata = new Dictionary<string, string> { ["Order_Id"] = Job.Text }
        };

        // Act
        await StartAsync(OneByOne(webhook, NewSite().Url("/a")));
        var received = await receiver.WaitForAsync(1, Ct);

        // Assert
        secret.Should().NotBeEmpty();
        received[0].Headers["Content-Type"].Should().Be("application/json; charset=utf-8");
        received[0].Headers["Authorization"].Should().Be(Job.Secret);
        received[0].Headers["X-Crawlstone-Signature"].Should().Be(
            WebhookReceiver.SignatureOf(received[0].Body, secret));
        received[0].Headers.Should().NotContainKey("X-Firecrawl-Signature");
        received[0].Json["metadata"]!["Order_Id"]!.GetValue<string>().Should().Be(Job.Text);
    }

    [Fact]
    public async Task Given_A_Job_Of_A_Key_The_Main_Secret_Signs_It()
    {
        // Arrange
        var receiver = NewReceiver();
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        await StartAsync(OneByOne(StartOnly(receiver), NewSite().Url("/a")), key);
        var received = await receiver.WaitForAsync(1, Ct);

        // Assert
        received[0].IsSignedWith(MainSecret).Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Secret_Per_Key_Each_Key_Signs_With_Its_Own_And_No_Other()
    {
        // Arrange
        var receiver = NewReceiver();
        var otherReceiver = NewReceiver();
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        var secret = Service<WebhookSecret>().Of(key.Id)!;
        var otherSecret = Service<WebhookSecret>().Of(other.Id)!;
        using var setting = new SecretPerKey(Fixture);

        // Act
        await StartAsync(OneByOne(StartOnly(receiver), NewSite().Url("/a")), key);
        await StartAsync(OneByOne(StartOnly(otherReceiver), NewSite().Url("/a")), other);
        var received = await receiver.WaitForAsync(1, Ct);
        var otherReceived = await otherReceiver.WaitForAsync(1, Ct);

        // Assert
        received[0].IsSignedWith(secret).Should().BeTrue();
        received[0].IsSignedWith(otherSecret).Should().BeFalse();
        received[0].IsSignedWith(MainSecret).Should().BeFalse();

        otherReceived[0].IsSignedWith(otherSecret).Should().BeTrue();
        otherReceived[0].IsSignedWith(secret).Should().BeFalse();
        otherReceived[0].IsSignedWith(MainSecret).Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Secret_Per_Key_A_Job_Without_A_Key_Signs_With_The_Main_Secret()
    {
        // Arrange
        var receiver = NewReceiver();
        using var setting = new SecretPerKey(Fixture);

        // Act
        await StartAsync(OneByOne(StartOnly(receiver), NewSite().Url("/a")));
        var received = await receiver.WaitForAsync(1, Ct);

        // Assert
        received[0].IsSignedWith(MainSecret).Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Choice_Of_Events_The_Others_Are_Not_Told()
    {
        // Arrange
        var receiver = NewReceiver();
        var webhook = receiver.Webhook with
        {
            Events = [WebhookEvent.Completed, WebhookEvent.Failed]
        };

        // Act
        var id = await StartAsync(OneByOne(webhook, NewSite().Urls(3)));
        await receiver.WaitForAsync(1, Ct);
        var deliveries = await WaitForDeliveriesAsync(id, AreDelivered);

        // Assert
        receiver.Types.Should().Equal("job.completed");
        deliveries.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Crawl_Whose_Start_Fails_It_Tells_Of_The_Failure()
    {
        // Arrange
        var receiver = NewReceiver();
        var site = NewSite();
        site.Answer = FailOn("/");
        var request = Crawl(site.Url("/")) with
        {
            Webhook = receiver.Webhook
        };

        // Act
        await StartAsync(request);
        var received = await receiver.WaitForAsync(3, Ct);

        // Assert
        receiver.Types.Should().Equal("job.started", "job.page", "job.failed");
        received[2].Json["job"]!["error"]!.GetValue<string>().Should().Be("The page is broken.");
    }

    [Fact]
    public async Task Given_A_Job_That_Is_Cancelled_No_End_Is_Told()
    {
        // Arrange
        var held = new HeldPages(1);
        var receiver = NewReceiver();
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(OneByOne(receiver.Webhook, site.Urls(2)));
        await held.Arrived.WaitAsync(Ct);
        await WaitForDeliveriesAsync(id, AreDelivered);

        // Act
        await Canceller.CancelAsync(id, Member, Ct);
        var deliveries = await DeliveriesOfAsync(id);

        // Assert
        deliveries.Select(delivery => delivery.Event).Should().Equal(WebhookEvent.Started);
    }

    [Fact]
    public async Task Given_A_Receiver_That_Fails_First_It_Gets_The_Same_Event_A_Minute_Later()
    {
        // Arrange
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.InTurn(SiteAnswers.Status(500), SiteAnswers.Status(204));
        var id = await StartAsync(OneByOne(StartOnly(receiver), NewSite().Url("/a")));
        await WaitForDeliveriesAsync(id, all => all[0].Tries == 1);

        // Act
        Fixture.Clock.Advance(PastFirstRetry);
        var deliveries = await WaitForDeliveriesAsync(id, AreDelivered);

        // Assert
        receiver.Received.Should().HaveCount(2);
        receiver.Received[1].Id.Should().Be(receiver.Received[0].Id);
        deliveries[0].Attempts.Select(attempt => attempt.StatusCode).Should().Equal(500, 204);
    }

    [Fact]
    public async Task Given_A_Receiver_That_Always_Fails_The_Event_Is_Given_Up_After_Three_More_Tries()
    {
        // Arrange
        int[] minutes = [1, 5, 15];
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.Status(500);
        var id = await StartAsync(OneByOne(StartOnly(receiver), NewSite().Url("/a")));

        // Act
        foreach (var (index, minute) in minutes.Index())
        {
            await WaitForDeliveriesAsync(id, all => all[0].Tries == index + 1);
            Fixture.Clock.Advance(TimeSpan.FromMinutes(minute) + WebhookSender.Interval);
        }

        var deliveries = await WaitForDeliveriesAsync(id, all => all[0].State is not WebhookDeliveryState.Pending);

        // Assert
        receiver.Received.Should().HaveCount(4);
        deliveries[0].State.Should().Be(WebhookDeliveryState.GivenUp);
        deliveries[0].Error.Should().Be("The receiver answered 500.");
    }

    [Fact]
    public async Task Given_A_Receiver_That_Redirects_Crawlstone_Does_Not_Follow()
    {
        // Arrange
        var target = Fixture.Site.NewHost();
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.Redirect(target.Url("/inside"), 307);

        // Act
        var id = await StartAsync(OneByOne(StartOnly(receiver), NewSite().Url("/a")));
        var deliveries = await WaitForDeliveriesAsync(id, all => all[0].Tries == 1);

        // Assert
        target.Requests.Should().BeEmpty();
        deliveries[0].Attempts[0].StatusCode.Should().Be(307);
        deliveries[0].State.Should().Be(WebhookDeliveryState.Pending);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Given_A_Host_That_Turns_Private_After_The_Check_Nothing_Reaches_It(int publicAnswers)
    {
        // Arrange
        var name = $"turncoat-{publicAnswers}.example";
        IPAddress[] open = [IPAddress.Parse("93.184.216.34")];
        IPAddress[] inside = [IPAddress.Loopback];
        Fixture.Site.Resolver.Answer(name, [.. Enumerable.Repeat(open, publicAnswers), inside]);
        var webhook = new JobWebhook
        {
            Url = new Uri($"http://{name}:{Fixture.Site.Port}/hook"),
            Events = [WebhookEvent.Started]
        };

        // Act
        var id = await StartAsync(OneByOne(webhook, NewSite().Url("/a")));
        var deliveries = await WaitForDeliveriesAsync(id, all => all[0].Tries == 1);

        // Assert
        deliveries[0].Attempts[0].StatusCode.Should().BeNull();
        deliveries[0].Attempts[0].Error.Should().Contain("off limits");
        Fixture.Site.Requests.Should().NotContain(request => request.Host == name);
    }

    [Fact]
    public async Task Given_An_Endless_Answer_The_Status_Alone_Counts()
    {
        // Arrange
        var left = new TaskCompletionSource();
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.Endless(left);

        // Act
        var id = await StartAsync(OneByOne(StartOnly(receiver), NewSite().Url("/a")));
        var deliveries = await WaitForDeliveriesAsync(id, AreDelivered);

        // Assert
        deliveries[0].Attempts.Should().ContainSingle();
        await left.Task.WaitAsync(Ct);
    }

    [Fact]
    public async Task Given_A_Job_Of_The_Compat_Facade_Its_Webhook_Gets_The_Shape_Of_Firecrawl()
    {
        // Arrange
        var receiver = NewReceiver();
        var request = Crawl(NewSite().Url("/")) with
        {
            Webhook = receiver.Webhook
        };

        // Act
        var job = await Starter.StartCrawlAsync(request, Member, key: null, Ct, JobFacade.Compat);
        var received = await receiver.WaitForAsync(3, Ct);

        // Assert
        receiver.Types.Should().Equal("crawl.started", "crawl.page", "crawl.completed");
        received.Should().OnlyContain(webhook => webhook.Id == job.Id.ToString());
        received.Should().OnlyContain(webhook => webhook.Json["success"]!.GetValue<bool>());
        received.Should().OnlyContain(webhook => webhook.Json["data"] is System.Text.Json.Nodes.JsonArray);
        received[1].Headers["X-Firecrawl-Signature"].Should().Be(received[1].Headers["X-Crawlstone-Signature"]);
    }

    private static Func<ScrapeRequest, CancellationToken, Task<ScrapeResult>> FailOn(string path) =>
        (request, _) => request.Url.AbsolutePath == path
            ? throw new CrawlstoneException(new CrawlstoneError(ErrorCode.Unprocessable, "The page is broken."))
            : Task.FromResult(ScriptedSite.PageOf(request.Url));

    private static bool AreDelivered(IReadOnlyList<WebhookDelivery> deliveries) =>
        deliveries.All(delivery => delivery.State is WebhookDeliveryState.Delivered);
}
