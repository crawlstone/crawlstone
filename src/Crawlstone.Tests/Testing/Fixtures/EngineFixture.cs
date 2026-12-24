using Crawlstone.Engine.Infrastructure.DataProtection;
using Crawlstone.Tests.Infrastructure.DataProtection.Support;
using Microsoft.AspNetCore.Hosting;

namespace Crawlstone.Tests.Testing.Fixtures;

// A host of the Engine alone: no dashboard, no sign-in and nothing of Program
public sealed class EngineFixture(PostgresServer server) : FixtureBase(server)
{
    private const string Certificate = $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.Certificate)}";

    protected override Task<IAlbaHost> StartHostAsync(Action<IWebHostBuilder> configureSettings) =>
        TestHost.StartEngineAsync(
            builder =>
            {
                configureSettings(builder);
                builder.UseSetting($"{Certificate}:{nameof(KeyCertificate.Pkcs12)}", TestCertificates.CreatePkcs12());
                builder.UseSetting($"{Certificate}:{nameof(KeyCertificate.Password)}", TestCertificates.Password);
            },
            ConfigureServices);
}
