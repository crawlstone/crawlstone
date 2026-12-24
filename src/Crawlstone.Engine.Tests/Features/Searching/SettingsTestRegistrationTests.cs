using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Tests.Features.Searching.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Features.Searching;

public class SettingsTestRegistrationTests(SearchingFixture fixture) : SearchingTestBase(fixture)
{
    [Fact]
    public void Every_Test_Stands_Under_A_Setting_There_Is()
    {
        // Arrange
        var paths = Host.Services
            .GetRequiredService<SettingsCatalog>()
            .Sections.SelectMany(section => section.Settings)
            .Select(setting => setting.Path);

        // Act
        var tests = Host.Services.GetServices<ISettingsTest>().ToList();

        // Assert
        tests.Select(test => test.Name).Should().BeEquivalentTo("SearXNG", "Brave", "Serper", "model");
        tests.Select(test => test.SettingPath).Should().BeSubsetOf(paths);
    }
}
