using Flint.Infrastructure.Authentication;
using Flint.Tests.Infrastructure.Hosting.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace Flint.Tests.Infrastructure.Authentication;

public class DevelopmentSwitchTests : UnitTestBase
{
    [Fact]
    public async Task Given_The_Switch_On_In_Production_The_Host_Does_Not_Start()
    {
        // Arrange
        await using var factory = new FailingStartFactory().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Production);
            builder.UseSetting("ConnectionStrings:Flint", "Host=database.invalid");
            builder.UseSetting(SignInModes.DevelopmentSwitch, "true");
        });

        // Act
        var starting = () => factory.Server;

        // Assert
        starting.Should().Throw<InvalidOperationException>().WithMessage($"{SignInModes.DevelopmentSwitch}*");
    }
}
