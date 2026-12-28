using Crawlstone.Engine.Infrastructure.Security.DataProtection;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Microsoft.AspNetCore.Hosting;
using Wolverine;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.DataProtection.Support;

// Starts Crawlstone again and again on one database, each time with other certificates
public static class CertifiedHosts
{
    public static async Task<IAlbaHost> StartAsync(
        string connectionString, string certificate, string? previous = null, string? lost = null)
    {
        return await TestHost.StartAsync(builder =>
        {
            builder.UseSetting("Database:ConnectionString", connectionString);
            builder.UseSetting(ShutdownOptions.GracePeriodKey, "00:00:02");
            builder.UseSetting("Logging:LogLevel:Default", "Error");
            builder.UseSetting(TelemetryConfiguration.OtlpEndpointVariable, "");
            Certify(builder, "Certificate", "CertificatePassword", certificate);
            if (previous is not null)
            {
                Certify(builder, "PreviousCertificates:0:Pkcs12", "PreviousCertificates:0:Password", previous);
            }

            if (lost is not null) builder.UseSetting($"{KeyProtectionOptions.Section}:LostCertificates:0", lost);

            builder.ConfigureServices(services => services.RunWolverineInSoloMode());
        });
    }

    private static void Certify(IWebHostBuilder builder, string setting, string password, string pkcs12)
    {
        builder.UseSetting($"{KeyProtectionOptions.Section}:{setting}", pkcs12);
        builder.UseSetting($"{KeyProtectionOptions.Section}:{password}", TestCertificates.Password);
    }
}
