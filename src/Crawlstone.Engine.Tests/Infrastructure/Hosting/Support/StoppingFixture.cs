using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Tests.Features.Settings.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Hosting.Support;

// A host of one test, which stops it
public sealed class StoppingFixture(PostgresServer server) : FixtureBase(server)
{
    public LogRecorder Logs { get; } = new();

    // Kept from the start, since the host takes its services with it
    public FirstToStop Watcher { get; private set; } = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Watcher = Host.Services.GetRequiredService<FirstToStop>();
    }

    protected override void Configure(IWebHostBuilder builder)
    {
        // So the second page of a job waits for the first
        builder.UseSetting(RuntimeSettingsRegistration.KeyOf($"Jobs:{nameof(JobsOptions.Workers)}"), "1");

        builder.ConfigureServices(services =>
        {
            Logs.Register(services);
            services.AddSingleton<FirstToStop>();
            services.AddSingleton<IScraper>(provider =>
                new ActingScraper(ActivatorUtilities.CreateInstance<Scraper>(provider)));
            services.AddHostedService(provider => provider.GetRequiredService<FirstToStop>());
        });
    }
}
