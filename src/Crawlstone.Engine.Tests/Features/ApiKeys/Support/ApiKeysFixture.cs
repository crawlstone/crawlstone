using Crawlstone.Engine.Infrastructure.Hosting;
using Crawlstone.Engine.Infrastructure.Persistence;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Engine.Tests.Security.Secrets.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Crawlstone.Engine.Tests.Features.ApiKeys.Support;

// Two instances on one database; the first one records everything it logs
public sealed class ApiKeysFixture(PostgresServer server) : FixtureBase(server)
{
    public FullLog Logs { get; } = new();

    public IAlbaHost Other { get; private set; } = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Other = await StartInstanceAsync();
    }

    protected override void Configure(IWebHostBuilder builder) => builder.ConfigureServices(Logs.Register);

    public async Task<IAlbaHost> StartInstanceAsync()
    {
        var connectionString = Host.Services
            .GetRequiredService<IConfiguration>()
            .GetConnectionString(PersistenceRegistration.ConnectionStringName);

        return await TestHost.StartAsync(builder =>
        {
            builder.UseSetting($"ConnectionStrings:{PersistenceRegistration.ConnectionStringName}", connectionString);
            builder.UseSetting($"{ShutdownOptions.Section}:{nameof(ShutdownOptions.GracePeriod)}", "00:00:02");
            builder.UseSetting("Logging:LogLevel:Default", "Warning");
            builder.UseSetting(TelemetryRegistration.OtlpEndpointVariable, "");
            builder.ConfigureServices(services =>
            {
                services.RunWolverineInSoloMode();
                services.AddSingleton<TimeProvider>(Clock);
                services.ConfigureWolverine(options =>
                    options.Discovery.IncludeAssembly(typeof(CallerEndpoints).Assembly));
            });
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await Other.DisposeAsync();
        await base.DisposeAsync();
    }
}
