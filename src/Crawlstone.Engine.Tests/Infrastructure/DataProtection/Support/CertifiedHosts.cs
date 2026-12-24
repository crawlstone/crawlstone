using Crawlstone.Engine.Infrastructure.DataProtection;
using Crawlstone.Engine.Infrastructure.Hosting;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Microsoft.AspNetCore.Hosting;
using Wolverine;

namespace Crawlstone.Engine.Tests.Infrastructure.DataProtection.Support;

/// <summary>Starts Crawlstone again and again on one database, each time with other certificates.</summary>
public static class CertifiedHosts
{
    public static async Task<IAlbaHost> StartAsync(
        string connectionString, string certificate, string? previous = null, string? lost = null)
    {
        return await TestHost.StartAsync(builder =>
        {
            builder.UseSetting("ConnectionStrings:Crawlstone", connectionString);
            builder.UseSetting($"{ShutdownOptions.Section}:{nameof(ShutdownOptions.GracePeriod)}", "00:00:02");
            builder.UseSetting("Logging:LogLevel:Default", "Error");
            builder.UseSetting(TelemetryRegistration.OtlpEndpointVariable, "");
            Certify(builder, "Certificate", certificate);
            if (previous is not null) Certify(builder, "PreviousCertificates:0", previous);
            if (lost is not null) builder.UseSetting($"{KeyProtectionOptions.Section}:LostCertificates:0", lost);

            builder.ConfigureServices(services => services.RunWolverineInSoloMode());
        });
    }

    private static void Certify(IWebHostBuilder builder, string setting, string pkcs12)
    {
        builder.UseSetting($"{KeyProtectionOptions.Section}:{setting}:Pkcs12", pkcs12);
        builder.UseSetting($"{KeyProtectionOptions.Section}:{setting}:Password", TestCertificates.Password);
    }
}
