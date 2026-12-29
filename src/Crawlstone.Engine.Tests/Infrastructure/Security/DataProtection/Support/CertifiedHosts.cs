using Crawlstone.Engine.Infrastructure.Security.DataProtection;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Microsoft.AspNetCore.Hosting;
using Wolverine;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.DataProtection.Support;

// Starts Crawlstone again and again on one database, each time with other keys or certificates
public static class CertifiedHosts
{
    public static Task<IAlbaHost> StartAsync(
        string connectionString, string certificate, string? previous = null, string? lost = null)
    {
        List<(string, string)> settings =
        [
            ("Certificate", certificate),
            ("CertificatePassword", TestCertificates.Password)
        ];

        if (previous is not null)
        {
            settings.Add(("PreviousCertificates:0:Pkcs12", previous));
            settings.Add(("PreviousCertificates:0:Password", TestCertificates.Password));
        }

        if (lost is not null) settings.Add(("LostCertificates:0", lost));

        return StartAsync(connectionString, settings);
    }

    // The names are those within the section
    public static async Task<IAlbaHost> StartAsync(
        string connectionString, IReadOnlyCollection<(string Name, string Value)> settings)
    {
        return await TestHost.StartAsync(builder =>
        {
            builder.UseSetting("Database:ConnectionString", connectionString);
            builder.UseSetting(ShutdownOptions.GracePeriodKey, "00:00:02");
            builder.UseSetting("Logging:LogLevel:Default", "Error");
            builder.UseSetting(TelemetryConfiguration.OtlpEndpointVariable, "");

            foreach (var (name, value) in settings)
            {
                builder.UseSetting($"{KeyProtectionOptions.Section}:{name}", value);
            }

            builder.ConfigureServices(services => services.RunWolverineInSoloMode());
        });
    }
}
