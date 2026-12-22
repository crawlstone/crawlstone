using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Infrastructure.Hosting.Support;

// A host of one test, which stops it
public sealed class StoppingFixture(PostgresServer server) : FixtureBase(server)
{
    // Kept from the start, since the host takes its services with it
    public FirstToStop Watcher { get; private set; } = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Watcher = Host.Services.GetRequiredService<FirstToStop>();
    }

    protected override void Configure(IWebHostBuilder builder) =>
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<FirstToStop>();
            services.AddHostedService(provider => provider.GetRequiredService<FirstToStop>());
        });
}
