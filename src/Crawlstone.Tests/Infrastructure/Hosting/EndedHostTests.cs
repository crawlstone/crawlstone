using Crawlstone.Tests.Features.Content.Support;
using Crawlstone.Tests.Infrastructure.Hosting.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Infrastructure.Hosting;

/// <summary>What a host held goes with it: a run starts hundreds, and each that stays costs megabytes.</summary>
[Collection(nameof(AloneCollection))]
public class EndedHostTests(PostgresServer server) : UnitTestBase
{
    private const int Hosts = 3;

    private const string Reason = "No start today.";

    private readonly List<WeakReference> _hosts = [];

    [Fact]
    public async Task Given_Hosts_That_Ended_Nothing_Keeps_Them()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("EndedHost");

        // Act
        for (var started = 0; started < Hosts; started++)
        {
            await using var host = await TestHost.StartAsync(builder => Configure(builder, database));
        }

        // Assert
        AssertGone();
    }

    [Fact]
    public async Task Given_Hosts_That_Did_Not_Start_Nothing_Keeps_Them()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("FailedHost");
        var start = () => TestHost.StartAsync(builder => Configure(builder, database, Reason));

        // Act
        for (var failed = 0; failed < Hosts; failed++)
        {
            await start.Should().ThrowAsync<InvalidOperationException>().WithMessage(Reason);
        }

        // Assert
        AssertGone();
    }

    [Fact]
    public async Task Given_Hosts_That_Did_Not_Start_Their_Factory_Keeps_None()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("FailedFactory");

        // Act
        for (var failed = 0; failed < Hosts; failed++)
        {
            await using var factory = new FailingStartFactory()
                .WithWebHostBuilder(builder => Configure(builder, database, Reason));

            var start = () => factory.Server;
            start.Should().Throw<InvalidOperationException>().WithMessage(Reason);
        }

        // Assert
        AssertGone();
    }

    private void Configure(IWebHostBuilder builder, string database, string? failure = null)
    {
        builder.UseSetting("ConnectionStrings:Crawlstone", database);
        builder.UseSetting("Logging:LogLevel:Default", "None");
        builder.UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", "");
        builder.ConfigureServices(services =>
        {
            services.AddHostedService(provider =>
            {
                _hosts.Add(new WeakReference(provider));
                return new FailingService(OnStart: failure);
            });
        });
    }

    // But for the last one, which a thread that worked for it may hold a moment longer
    private void AssertGone()
    {
        Collect();
        var alive = _hosts.SkipLast(1).Count(host => host.IsAlive);

        _hosts.Should().HaveCount(Hosts);
        alive.Should().Be(0);
    }

    private static void Collect()
    {
        for (var collected = 0; collected < 3; collected++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }
}
