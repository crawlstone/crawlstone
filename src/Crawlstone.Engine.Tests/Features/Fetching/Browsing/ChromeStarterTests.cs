using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Bases;
using Crawlstone.Engine.Tests.Testing.Options;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

[Collection(nameof(BrowserTestCollection))]
public class ChromeStarterTests : UnitTestBase
{
    private readonly StarterLog _log = new();

    [Fact]
    public async Task Given_A_System_That_Allows_The_Sandbox_Chrome_Has_It()
    {
        // Arrange
        using var chrome = ScriptedChrome.WithSandbox(TestChrome.Path);
        var starter = StarterOf(chrome, ChromeSandbox.Auto);

        // Act
        await StartAndEndAsync(starter);
        var health = await CheckAsync(starter);

        // Assert
        chrome.ReadStarts().Should().Equal(ScriptedChrome.Sandboxed);
        health.Status.Should().Be(HealthStatus.Healthy);
        _log.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_System_That_Refuses_The_Sandbox_Chrome_Does_Without_And_One_Warning_Tells()
    {
        // Arrange
        using var chrome = ScriptedChrome.WithoutSandbox(TestChrome.Path);
        var starter = StarterOf(chrome, ChromeSandbox.Auto);

        // Act
        await StartAndEndAsync(starter);
        await StartAndEndAsync(starter);
        var health = await CheckAsync(starter);

        // Assert
        chrome.ReadStarts().Should().Equal(
            ScriptedChrome.Sandboxed, ScriptedChrome.Unprotected, ScriptedChrome.Unprotected);
        health.Status.Should().Be(HealthStatus.Degraded);
        _log.Warnings.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Sandbox_That_Worked_Before_A_Refusal_Does_Not_Cost_It()
    {
        // Arrange
        using var chrome = ScriptedChrome.WithSandboxOnce(TestChrome.Path);
        var starter = StarterOf(chrome, ChromeSandbox.Auto);
        await StartAndEndAsync(starter);

        // Act
        var start = () => StartAndEndAsync(starter);

        // Assert
        await start.Should().ThrowAsync<PlaywrightException>();
        chrome.ReadStarts().Should().Equal(ScriptedChrome.Sandboxed, ScriptedChrome.Sandboxed);
        starter.IsRefused.Should().BeFalse();
    }

    [Theory]
    [InlineData(nameof(ChromeSandbox.On), true)]
    [InlineData(nameof(ChromeSandbox.Auto), false)]
    public async Task Given_A_Sandbox_That_Must_Be_Or_Another_Failure_Chrome_Never_Starts_Without(
        string sandbox, bool isRefused)
    {
        // Arrange
        using var chrome = isRefused
            ? ScriptedChrome.WithoutSandbox(TestChrome.Path)
            : ScriptedChrome.Broken(TestChrome.Path);

        var starter = StarterOf(chrome, Enum.Parse<ChromeSandbox>(sandbox));

        // Act
        var start = () => StartAndEndAsync(starter);

        // Assert
        await start.Should().ThrowAsync<PlaywrightException>();
        chrome.ReadStarts().Should().Equal(ScriptedChrome.Sandboxed);
        starter.IsRefused.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Sandbox_Switched_Off_Chrome_Is_Not_Asked_For_One()
    {
        // Arrange
        using var chrome = ScriptedChrome.WithSandbox(TestChrome.Path);
        var starter = StarterOf(chrome, ChromeSandbox.Off);

        // Act
        await StartAndEndAsync(starter);

        // Assert
        chrome.ReadStarts().Should().Equal(ScriptedChrome.Unprotected);
        _log.Warnings.Should().BeEmpty();
    }

    private ChromeStarter StarterOf(ScriptedChrome chrome, ChromeSandbox sandbox)
    {
        var options = new ChromeOptions
        {
            Path = chrome.Path,
            Sandbox = sandbox
        };

        return new ChromeStarter(
            new FixedOptions<ChromeOptions>(options), new NetworkClock(TimeProvider.System), _log);
    }

    private static async Task StartAndEndAsync(ChromeStarter starter)
    {
        var chrome = await starter.StartAsync();
        await chrome.CloseAsync();
    }

    private static Task<HealthCheckResult> CheckAsync(ChromeStarter starter) =>
        new SandboxHealthCheck(starter).CheckHealthAsync(new HealthCheckContext(), Ct);
}
