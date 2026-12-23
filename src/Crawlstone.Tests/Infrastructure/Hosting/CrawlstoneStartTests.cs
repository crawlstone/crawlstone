using Crawlstone.Infrastructure.Hosting;
using Crawlstone.Tests.Features.Settings.Support;
using Crawlstone.Tests.Infrastructure.Hosting.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Crawlstone.Tests.Infrastructure.Hosting;

public class CrawlstoneStartTests : UnitTestBase
{
    private const string Reason = "Crawlstone:Sample is wrong";

    private readonly LogRecorder _log = new();

    [Fact]
    public async Task Given_A_Host_That_Can_Not_Be_Built_The_Reason_Is_Logged()
    {
        // Act
        var code = await CrawlstoneStart.RunHostAsync(() => throw new InvalidOperationException(Reason), Record);

        // Assert
        code.Should().Be(1);
        _log.Lines.Should().ContainSingle();
        _log.Text.Should().StartWith($"Critical: Crawlstone did not start. {Reason}");
    }

    [Fact]
    public async Task Given_A_Service_That_Does_Not_Start_The_Reason_Is_Logged()
    {
        // Act
        var code = await CrawlstoneStart.RunHostAsync(() => HostWith(new FailingService(OnStart: Reason)), Record);

        // Assert
        code.Should().Be(1);
        _log.Text.Should().StartWith($"Critical: Crawlstone did not start. {Reason}");
    }

    [Fact]
    public async Task Given_A_Service_That_Fails_At_The_Stop_It_Is_No_Failed_Start()
    {
        // Act
        var code = await CrawlstoneStart.RunHostAsync(() => HostWith(new FailingService(OnStop: Reason)), Record);

        // Assert
        code.Should().Be(1);
        _log.Text.Should().StartWith("Error: Crawlstone stopped");
        _log.Text.Should().NotContain("did not start");
    }

    [Fact]
    public async Task Given_A_Stop_Without_A_Failure_Nothing_Is_Said()
    {
        // Act
        var code = await CrawlstoneStart.RunHostAsync(() => HostWith(new FailingService()), Record);

        // Assert
        code.Should().Be(0);
        _log.Lines.Should().BeEmpty();
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("--seed-demo=true", false)]
    [InlineData("--urls=http://127.0.0.1:5080 --seed-demo=true", false)]
    [InlineData("db-patch /tmp/patch.sql -d marten://store/", true)]
    public void Given_Switches_Alone_They_Are_Settings_And_No_Command(string line, bool isCommand)
    {
        // Act
        var result = CrawlstoneStart.IsCommand(line.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        // Assert
        result.Should().Be(isCommand);
    }

    private void Record(ILoggingBuilder logging) => logging.AddProvider(_log);

    // Stops as soon as it has started
    private static WebApplication HostWith(FailingService service)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<IHostedService>(service);

        var app = builder.Build();
        app.Lifetime.ApplicationStarted.Register(app.Lifetime.StopApplication);

        return app;
    }
}
