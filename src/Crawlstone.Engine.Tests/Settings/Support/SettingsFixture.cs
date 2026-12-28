using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Engine.Settings.Options;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using FluentValidation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Crawlstone.Engine.Tests.Settings.Support;

// Two instances on one database that know the sample settings, and more of them for a test that watches one start
public sealed class SettingsFixture(PostgresServer server) : FixtureBase(server)
{
    // The heartbeat reloads too, which would hide a lost notification and a missing poll
    public static readonly TimeSpan NoHeartbeat = TimeSpan.FromHours(1);

    public IAlbaHost Other { get; private set; } = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Other = await StartInstanceAsync();
    }

    protected override void Configure(IWebHostBuilder builder) => builder.ConfigureServices(AddSampleSettings);

    public async Task<IAlbaHost> StartInstanceAsync(Action<IWebHostBuilder>? configure = null)
    {
        var connectionString = Host.Services
            .GetRequiredService<IConfiguration>()
            .GetValue<string>(PersistenceConfiguration.ConnectionStringKey);

        return await TestHost.StartAsync(builder =>
        {
            builder.UseSetting(PersistenceConfiguration.ConnectionStringKey, connectionString);
            builder.UseSetting(ShutdownOptions.GracePeriodKey, "00:00:02");
            builder.UseSetting("Logging:LogLevel:Default", "Warning");
            builder.UseSetting(TelemetryConfiguration.OtlpEndpointVariable, "");
            builder.ConfigureServices(services =>
            {
                services.RunWolverineInSoloMode();
                services.AddSingleton<TimeProvider>(Clock);
                AddSampleSettings(services);
            });
            configure?.Invoke(builder);
        });
    }

    private static void AddSampleSettings(IServiceCollection services)
    {
        services.AddSingleton<IValidator<SampleOptions>, SampleOptionsValidator>();
        services.AddOptionsWithFluentValidation<SampleOptions>(SampleOptions.Section);
        services.AddEditableSection<SampleOptions>(SampleOptions.Editable);
        services.Configure<SettingsWatcherOptions>(options => options.Heartbeat = NoHeartbeat);
    }

    public override async ValueTask DisposeAsync()
    {
        await Other.DisposeAsync();
        await base.DisposeAsync();
    }
}
