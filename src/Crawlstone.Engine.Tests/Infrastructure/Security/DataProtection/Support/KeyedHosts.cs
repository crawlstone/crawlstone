using Crawlstone.Engine.Infrastructure.Security.DataProtection;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Microsoft.AspNetCore.Hosting;
using Wolverine;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.DataProtection.Support;

// Starts Crawlstone again and again on one database, each time with other keys
public static class KeyedHosts
{
    public static async Task<IAlbaHost> StartAsync(
        string connectionString, string key, string? previous = null, string? lost = null)
    {
        return await TestHost.StartAsync(builder =>
        {
            builder.UseSetting("Database:ConnectionString", connectionString);
            builder.UseSetting(ShutdownOptions.GracePeriodKey, "00:00:02");
            builder.UseSetting("Logging:LogLevel:Default", "Error");
            builder.UseSetting(TelemetryConfiguration.OtlpEndpointVariable, "");
            builder.UseSetting($"{KeyProtectionOptions.Section}:Key", key);
            if (previous is not null) builder.UseSetting($"{KeyProtectionOptions.Section}:PreviousKeys:0", previous);
            if (lost is not null) builder.UseSetting($"{KeyProtectionOptions.Section}:LostKeys:0", lost);

            builder.ConfigureServices(services => services.RunWolverineInSoloMode());
        });
    }
}
