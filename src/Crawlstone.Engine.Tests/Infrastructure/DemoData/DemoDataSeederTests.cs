using Crawlstone.Engine.Infrastructure.DemoData;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Crawlstone.Engine.Tests.Infrastructure.DemoData;

public class DemoDataSeederTests : UnitTestBase
{
    [Theory]
    [InlineData("Development", "true", 1)]
    [InlineData("Development", "false", 0)]
    [InlineData("Production", "true", 0)]
    [InlineData("Staging", "true", 0)]
    public async Task Seeds_Only_When_Asked_And_In_Development(string environment, string asked, int seeded)
    {
        // Arrange
        var builder = Host.CreateApplicationBuilder(
            new HostApplicationBuilderSettings { EnvironmentName = environment });

        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection([new("seed-demo", asked)]);
        builder.Services.AddDemoData<CountedDemoData>();
        builder.Services.AddDemoData<CountedDemoData>();
        using var host = builder.Build();

        // Act
        await host.StartAsync(Ct);

        // Assert
        var data = host.Services.GetServices<IDemoData>().Cast<CountedDemoData>().Single();
        data.Seeded.Should().Be(seeded);
        await host.StopAsync(Ct);
    }

    private sealed class CountedDemoData : IDemoData
    {
        public int Seeded { get; private set; }

        public Task SeedAsync(CancellationToken cancellationToken)
        {
            Seeded++;
            return Task.CompletedTask;
        }
    }
}
