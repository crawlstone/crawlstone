using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Proxies.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Crawlstone.Engine.Tests.Jobs;

public class JobSecrecyTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Planted_Secret_The_Looks_At_The_Spans_The_Log_And_The_Tables_Find_It()
    {
        // Act
        var planted = Planted.PlantInSpan(Job.Secret);
        Host.Services.PlantInLog(Job.Secret);
        var rows = await Host.Services.PlantInTableAsync(Job.Secret, Ct);
        var found = await DatabaseText.WithAsync(Service<NpgsqlDataSource>(), [Job.Secret], Ct);

        // Assert
        found.Should().HaveCount(rows);
        string.Join('\n', Fixture.Spans.Lines).Should().ContainAll(planted);
        Fixture.Logs.Text.Should().ContainAll($"{Job.Secret}-message", $"{Job.Secret}-exception");
    }

    [Fact]
    public async Task Given_A_Secret_Header_No_Table_Holds_It_In_Clear_And_Every_Page_Gets_It()
    {
        // Arrange
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = Job.Secret
        };

        var scrape = new ScrapeOptions
        {
            Request = new RequestOptions { Headers = headers }
        };

        var site = NewSite();
        var request = Batch(site.Urls(2)) with
        {
            Scrape = scrape
        };

        // Act
        await WaitForEndAsync(await StartAsync(request));
        var rows = await DatabaseText.WithAsync(Service<NpgsqlDataSource>(), [Job.Secret], Ct);

        // Assert
        rows.Should().BeEmpty();
        site.Visits.Should().HaveCount(2);
        site.Visits.Should().OnlyContain(visit => visit.Request.Headers["Authorization"] == Job.Secret);
    }

    [Fact]
    public async Task Given_A_Webhook_Whose_Address_And_Header_Are_Secret_No_Table_And_No_Span_Holds_Them()
    {
        // Arrange
        var receiver = new WebhookReceiver(Fixture.Site.NewHost(), $"/{Job.Secret}");
        receiver.Answer = SiteAnswers.InTurn(SiteAnswers.Status(500), SiteAnswers.Status(200));
        var signing = Service<IOptionsMonitor<WebhooksOptions>>().CurrentValue.SigningSecret;
        var webhook = receiver.Webhook with
        {
            Headers = new Dictionary<string, string> { ["Authorization"] = Job.Secret }
        };

        // Act
        var id = await StartAsync(OneByOne(webhook, NewSite().Url("/a")));
        await WaitForDeliveriesAsync(id, all => all.Count == 3 && all.All(delivery => delivery.Tries > 0));
        var rows = await DatabaseText.WithAsync(Service<NpgsqlDataSource>(), [Job.Secret, signing], Ct);

        // Assert
        rows.Should().BeEmpty();
        Fixture.Spans.Lines.Should().Contain(line => line.StartsWith("job.webhook"));
        string.Join('\n', Fixture.Spans.Lines).Should().NotContain(Job.Secret);
    }

    [Fact]
    public async Task Given_A_Secret_Per_Key_No_Table_No_Span_And_No_Log_Holds_The_One_That_Signed()
    {
        // Arrange
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.InTurn(SiteAnswers.Status(500), SiteAnswers.Status(200));
        var key = await IssueKeyAsync(Job.KeyName);
        var secret = Service<WebhookSecret>().Of(key.Id)!;
        using var setting = new SecretPerKey(Fixture);

        // Act
        var id = await StartAsync(OneByOne(receiver.Webhook, NewSite().Url("/a")), key);
        await WaitForDeliveriesAsync(id, all => all.Count == 3 && all.All(delivery => delivery.Tries > 0));
        var rows = await DatabaseText.WithAsync(Service<NpgsqlDataSource>(), [secret], Ct);

        // Assert
        rows.Should().BeEmpty();
        Fixture.Logs.Text.Should().NotContain(secret);
        string.Join('\n', Fixture.Spans.Lines).Should().NotContain(secret);
        receiver.Received.Should().OnlyContain(webhook => webhook.IsSignedWith(secret));
    }
}
