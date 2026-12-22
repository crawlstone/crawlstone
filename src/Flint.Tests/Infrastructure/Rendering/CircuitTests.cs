using Microsoft.AspNetCore.Components.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flint.Tests.Infrastructure.Rendering;

[Collection(nameof(AppTestCollection))]
public class CircuitTests(AppFixture fixture) : TestBase(fixture)
{
    [Fact]
    public void Given_A_Tab_That_Was_Closed_Its_Circuit_Ends_Before_A_Call_To_It_Fails()
    {
        // Act
        var options = Host.Services.GetRequiredService<IOptions<CircuitOptions>>().Value;

        // Assert
        options.JSInteropDefaultCallTimeout.Should().BeGreaterThan(options.DisconnectedCircuitRetentionPeriod);
    }

    [Fact]
    public void The_Log_Of_Navigations_Which_Names_The_Address_Is_Off()
    {
        // Act
        var logger = Host.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Microsoft.AspNetCore.Components.Server.Circuits.RemoteNavigationManager");

        // Assert
        logger.IsEnabled(LogLevel.Critical).Should().BeFalse();
    }
}
