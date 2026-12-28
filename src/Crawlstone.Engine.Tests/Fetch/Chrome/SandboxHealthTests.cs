using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Infrastructure.Health;
using Crawlstone.Engine.Tests.Fetch.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Chrome;

public class SandboxHealthTests(SandboxFixture fixture) : TestBase(fixture), IClassFixture<SandboxFixture>
{
    [Fact]
    public async Task Given_A_Chrome_Without_Its_Sandbox_Crawlstone_Is_Ready_But_Degraded()
    {
        // Arrange
        var starter = Host.Services.GetRequiredService<ChromeStarter>();
        var chrome = await starter.StartAsync();
        await chrome.CloseAsync();

        // Act
        var result = await Host.Scenario(scenario => scenario.Get.Url(HealthRoutes.Ready));

        // Assert
        var body = await result.ReadAsTextAsync();
        body.Should().Be("Degraded");
    }
}
