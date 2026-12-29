using System.Net;
using System.Net.Sockets;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Jobs.Webhooks;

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
        var result = await client.SendAsync(webhook, JobFacade.Native, keyId: null, Content, Ct);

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
        var result = await client.SendAsync(receiver.Webhook, JobFacade.Native, keyId: null, Content, Ct);
        await client.EnsureAllowedAsync(Fixture.Site.NewHost().SecureUrl("/hook"), Ct);

        // Assert
        result.IsSilence.Should().BeFalse();
        result.IsAnswered.Should().BeFalse();
        receiver.Received.Should().BeEmpty();
        refusal.Should().BeOfType<CrawlstoneException>();
    }

    // As a server of HTTP/1.0 does that closes each connection without saying so
    [Fact]
    public async Task Given_A_Receiver_That_Left_The_Open_Connection_The_Event_Goes_Out_On_A_New_One()
    {
        // Arrange
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.InTurn(SiteAnswers.Status(204), BreakOff, SiteAnswers.Status(204));
        var client = ClientWith(new WebhooksOptions { AllowHttp = true, SigningSecret = Job.Secret });
        await client.SendAsync(receiver.Webhook, JobFacade.Native, keyId: null, Content, Ct);

        // Act
        var result = await client.SendAsync(receiver.Webhook, JobFacade.Native, keyId: null, Content, Ct);

        // Assert
        result.IsAnswered.Should().BeTrue();
        receiver.Received.Should().HaveCount(3);
    }

    [Fact]
    public async Task Given_A_Receiver_That_Leaves_A_New_Connection_The_Event_Goes_Out_Once()
    {
        // Arrange
        var receiver = NewReceiver();
        receiver.Answer = BreakOff;
        var client = ClientWith(new WebhooksOptions { AllowHttp = true, SigningSecret = Job.Secret });

        // Act
        var result = await client.SendAsync(receiver.Webhook, JobFacade.Native, keyId: null, Content, Ct);

        // Assert
        result.IsAnswered.Should().BeFalse();
        receiver.Received.Should().ContainSingle();
    }

    private static Task BreakOff(HttpContext context)
    {
        context.Abort();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Given_No_Secret_To_Sign_With_Nothing_Is_Sent()
    {
        // Arrange
        var receiver = NewReceiver();
        var client = ClientWith(new WebhooksOptions());

        // Act
        var result = await client.SendAsync(receiver.Webhook, JobFacade.Native, keyId: null, Content, Ct);

        // Assert
        result.IsUnsigned.Should().BeTrue();
        receiver.Received.Should().BeEmpty();
        result.Error.Should().Contain("secret");
    }

    [Fact]
    public async Task Given_A_Secret_Per_Key_But_No_Main_Secret_Nothing_Is_Sent()
    {
        // Arrange
        var receiver = NewReceiver();
        var client = ClientWith(new WebhooksOptions { SecretPerKey = true });

        // Act
        var result = await client.SendAsync(receiver.Webhook, JobFacade.Native, AggregateId, Content, Ct);

        // Assert
        result.IsUnsigned.Should().BeTrue();
        receiver.Received.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Secret_Per_Key_Both_Signatures_Of_The_Compat_Facade_Use_It()
    {
        // Arrange
        var receiver = NewReceiver();
        var secret = WebhookSecret.Of(Job.Secret, AggregateId)!;
        var client = ClientWith(new WebhooksOptions { SecretPerKey = true, SigningSecret = Job.Secret });

        // Act
        await client.SendAsync(receiver.Webhook, JobFacade.Compat, AggregateId, Content, Ct);

        // Assert
        var signature = WebhookReceiver.SignatureOf("{}", secret);
        receiver.Received.Should().ContainSingle();
        receiver.Received[0].Headers["X-Firecrawl-Signature"].Should().Be(signature);
        receiver.Received[0].Headers["X-Crawlstone-Signature"].Should().Be(signature);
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
        var result = await Service<WebhookClient>().SendAsync(webhook, JobFacade.Native, keyId: null, Content, Ct);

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
        var result = await Service<WebhookClient>().SendAsync(receiver.Webhook, JobFacade.Native, keyId: null, Content, Ct);
        gate.SetResult();

        // Assert
        result.IsAnswered.Should().BeFalse();
        result.Error.Should().Be("The receiver gave no answer within 10 seconds.");
        result.Duration.Should().BeCloseTo(WebhookClient.Timeout, TimeSpan.FromSeconds(3));
    }

    // The port takes the connection, and nobody answers the handshake
    [Fact]
    public async Task Given_A_Handshake_That_Outlasts_The_Connect_Timeout_The_Receiver_Is_Silent()
    {
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var pool = PoolWithConnectTimeout(seconds: 1);
        var client = ActivatorUtilities.CreateInstance<WebhookClient>(Host.Services, pool);
        var webhook = new JobWebhook
        {
            Url = new Uri($"https://{Fixture.Site.NewHost().Name}:{((IPEndPoint)listener.LocalEndpoint).Port}/hook")
        };

        // Act
        var result = await client.SendAsync(webhook, JobFacade.Native, keyId: null, Content, Ct);

        // Assert
        result.IsSilence.Should().BeTrue();
        result.Duration.Should().BeLessThan(WebhookClient.Timeout);
    }

    private HttpEgressPool PoolWithConnectTimeout(int seconds)
    {
        var options = new FetchingOptions
        {
            ConnectTimeoutSeconds = seconds
        };

        return ActivatorUtilities.CreateInstance<HttpEgressPool>(
            Host.Services, new OptionsMonitorStub<FetchingOptions>(options));
    }

    private WebhookClient ClientWith(WebhooksOptions options) =>
        ActivatorUtilities.CreateInstance<WebhookClient>(
            Host.Services, new OptionsMonitorStub<WebhooksOptions>(options));
}
