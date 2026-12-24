using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Webhooks;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Features.Jobs.Webhooks;

public class WebhookClientTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private static readonly byte[] Content = "{}"u8.ToArray();

    [Theory]
    [MemberData(nameof(RefusedHosts.All), MemberType = typeof(RefusedHosts))]
    public async Task Given_An_Address_That_Is_Not_Public_It_Is_Refused_And_Never_Dialed(string host)
    {
        // Arrange
        var client = Service<WebhookClient>();
        var webhook = new JobWebhook
        {
            Url = new Uri($"http://{host}:{Fixture.Site.Port}/hook")
        };

        // Act
        var refusal = await Record.ExceptionAsync(() => client.EnsureAllowedAsync(webhook.Url, Ct));
        var result = await client.SendAsync(webhook, JobFacade.Native, Content, Ct);

        // Assert
        refusal.Should().BeOfType<CrawlstoneException>();
        ((CrawlstoneException)refusal!).Error.Code.Should().Be(ErrorCode.BlockedAddress);
        result.IsAnswered.Should().BeFalse();
        result.Error.Should().Contain("off limits");
        Fixture.Site.Requests.Should().NotContain(request => request.Path == "/hook" && request.Host == host);
    }

    [Fact]
    public async Task Given_Settings_Without_Http_Only_Https_Is_Allowed()
    {
        // Arrange
        var receiver = NewReceiver();
        var client = ClientWith(new WebhooksOptions { AllowHttp = false, SigningSecret = Job.Secret });

        // Act
        var refusal = await Record.ExceptionAsync(() => client.EnsureAllowedAsync(receiver.Url, Ct));
        var result = await client.SendAsync(receiver.Webhook, JobFacade.Native, Content, Ct);
        await client.EnsureAllowedAsync(Fixture.Site.NewHost().SecureUrl("/hook"), Ct);

        // Assert
        result.IsSilence.Should().BeFalse();
        result.IsAnswered.Should().BeFalse();
        receiver.Received.Should().BeEmpty();
        refusal.Should().BeOfType<CrawlstoneException>();
    }

    [Fact]
    public async Task Given_No_Secret_To_Sign_With_Nothing_Is_Sent()
    {
        // Arrange
        var receiver = NewReceiver();
        var client = ClientWith(new WebhooksOptions());

        // Act
        var result = await client.SendAsync(receiver.Webhook, JobFacade.Native, Content, Ct);

        // Assert
        result.IsUnsigned.Should().BeTrue();
        receiver.Received.Should().BeEmpty();
        result.Error.Should().Contain("secret");
    }

    [Fact]
    public async Task Given_A_Certificate_Nobody_Trusts_Nothing_Is_Sent()
    {
        // Arrange
        var host = Fixture.Site.NewHost().Answer("/hook", SiteAnswers.Status(200));
        var webhook = new JobWebhook
        {
            Url = host.SecureUrl("/hook")
        };

        // Act
        var result = await Service<WebhookClient>().SendAsync(webhook, JobFacade.Native, Content, Ct);

        // Assert
        host.Requests.Should().BeEmpty();
        result.IsAnswered.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Receiver_That_Does_Not_Answer_It_Is_Left_After_Ten_Seconds()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.Held(gate.Task, SiteAnswers.Status(200));

        // Act
        var result = await Service<WebhookClient>().SendAsync(receiver.Webhook, JobFacade.Native, Content, Ct);
        gate.SetResult();

        // Assert
        result.IsAnswered.Should().BeFalse();
        result.Error.Should().Be("The receiver gave no answer within 10 seconds.");
        result.Duration.Should().BeCloseTo(WebhookClient.Timeout, TimeSpan.FromSeconds(3));
    }

    private WebhookClient ClientWith(WebhooksOptions options) =>
        ActivatorUtilities.CreateInstance<WebhookClient>(
            Host.Services, new OptionsMonitorStub<WebhooksOptions>(options));
}
