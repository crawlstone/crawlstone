using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Security.DataProtection;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Security.Options;
using Crawlstone.Security.SignIn;
using Crawlstone.Tests.Security.DataProtection.Support;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Crawlstone.Tests.Security.Support;

// The host as production runs it: the provider's sign-in and an encrypted key ring, with nobody signed in
public sealed class ProductionFixture(PostgresServer server) : FixtureBase(server)
{
    public const string RequiredGroup = "crawlstone-testers";

    public const string AuthorizationEndpoint = "https://identity.example/authorize";

    private const string Certificate = $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.Certificate)}";

    private const string CertificatePassword =
        $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.CertificatePassword)}";

    // One for all hosts of the fixture, or a second could not read the key ring of the first
    private readonly string _pkcs12 = TestCertificates.CreatePkcs12();

    // Every request as Traefik forwards it, over https, which the Secure cookies need
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Host.BeforeEach(context => context.Request.Scheme = Uri.UriSchemeHttps);
    }

    protected override void Configure(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Production);
        builder.UseSetting(SettingOf(nameof(IdentityProviderOptions.Authority)), "https://identity.example/crawlstone");
        builder.UseSetting(SettingOf(nameof(IdentityProviderOptions.ClientId)), "crawlstone");
        builder.UseSetting(SettingOf(nameof(IdentityProviderOptions.ClientSecret)), "test-client-secret");
        builder.UseSetting(SettingOf(nameof(IdentityProviderOptions.RequiredGroup)), RequiredGroup);
        builder.UseSetting(Certificate, _pkcs12);
        builder.UseSetting(CertificatePassword, TestCertificates.Password);

        // The provider's metadata, so no test asks an identity provider for it
        builder.ConfigureServices(services =>
            services.Configure<OpenIdConnectOptions>(SignInSchemes.IdentityProvider, DescribeProvider));
    }

    // After a restart with one more setting in the environment
    public Task<IAlbaHost> StartAgainAsync(string key, string value)
    {
        const string connection = PersistenceConfiguration.ConnectionStringKey;
        var database = Host.Services.GetRequiredService<IConfiguration>()[connection];

        return StartHostAsync(builder =>
        {
            builder.UseSetting(key, value);
            builder.UseSetting(connection, database);
            builder.UseSetting("Logging:LogLevel:Default", "Warning");
            builder.UseSetting(TelemetryConfiguration.OtlpEndpointVariable, "");
            builder.UseSetting(ShutdownOptions.GracePeriodKey, "00:00:02");
        });
    }

    private static string SettingOf(string name) => $"{IdentityProviderOptions.Section}:{name}";

    private static void DescribeProvider(OpenIdConnectOptions options) =>
        options.Configuration = new OpenIdConnectConfiguration
        {
            AuthorizationEndpoint = AuthorizationEndpoint
        };
}
