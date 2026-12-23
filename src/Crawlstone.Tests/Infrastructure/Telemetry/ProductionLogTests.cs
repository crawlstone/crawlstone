using Crawlstone.Tests.Infrastructure.Authentication.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;

namespace Crawlstone.Tests.Infrastructure.Telemetry;

[Collection(nameof(ProductionTestCollection))]
public class ProductionLogTests(ProductionFixture fixture) : TestBase(fixture)
{
    [Fact]
    public void Given_Production_The_Console_Gets_Json_Without_The_Paths_Of_The_Scopes()
    {
        // Act
        var console = Host.Services.GetRequiredService<IOptions<ConsoleLoggerOptions>>().Value;
        var json = Host.Services.GetRequiredService<IOptions<JsonConsoleFormatterOptions>>().Value;

        // Assert
        console.FormatterName.Should().Be(ConsoleFormatterNames.Json);
        json.IncludeScopes.Should().BeFalse();
    }
}
