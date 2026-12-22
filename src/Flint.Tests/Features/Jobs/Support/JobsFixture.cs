using Flint.Features.Scraping;
using Flint.Infrastructure.Hosting;
using Flint.Infrastructure.Persistence;
using Flint.Infrastructure.Telemetry;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Flint.Tests.Features.Jobs.Support;

public sealed class JobsFixture(PostgresServer server) : FixtureBase(server)
{
    // Another instance on the same database, for the same sites
    public IAlbaHost Other { get; private set; } = null!;

    public ScriptedSites Sites { get; } = new();

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Other = await AlbaHost.For<Program>(ConfigureOther);
    }

    protected override void Configure(IWebHostBuilder builder) => builder.ConfigureTestServices(Script);

    private void ConfigureOther(IWebHostBuilder builder)
    {
        var connectionString = Host.Services
            .GetRequiredService<IConfiguration>()
            .GetConnectionString(PersistenceRegistration.ConnectionStringName);

        builder.UseSetting($"ConnectionStrings:{PersistenceRegistration.ConnectionStringName}", connectionString);
        builder.UseSetting($"{ShutdownOptions.Section}:{nameof(ShutdownOptions.GracePeriod)}", "00:00:02");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting(TelemetryRegistration.OtlpEndpointVariable, "");
        builder.ConfigureServices(services =>
        {
            services.RunWolverineInSoloMode();
            services.AddSingleton<TimeProvider>(Clock);
        });

        builder.ConfigureTestServices(Script);
    }

    private void Script(IServiceCollection services) =>
        services.AddSingleton<IScraper>(provider =>
            new ScriptedScraper(ActivatorUtilities.CreateInstance<Scraper>(provider), Sites));

    public override async ValueTask DisposeAsync()
    {
        await Other.DisposeAsync();
        await base.DisposeAsync();
    }
}
