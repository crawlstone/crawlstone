using Crawlstone.Infrastructure.Authentication;
using Crawlstone.Infrastructure.DataProtection;
using Crawlstone.Tests.Infrastructure.DataProtection.Support;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Crawlstone.Tests.Infrastructure.Authentication.Support;

// The host as production runs it: Authentik's sign-in and an encrypted key ring, with nobody signed in
public sealed class ProductionFixture(PostgresServer server) : FixtureBase(server)
{
    public const string RequiredGroup = "crawlstone-testers";

    public const string AuthorizationEndpoint = "https://identity.example/authorize";

    private const string Certificate = $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.Certificate)}";

    // Every request as Traefik forwards it, over https, which the Secure cookies need
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Host.BeforeEach(context => context.Request.Scheme = Uri.UriSchemeHttps);
    }

    protected override void Configure(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Production);
        builder.UseSetting(SettingOf(nameof(AuthentikOptions.Authority)), "https://identity.example/crawlstone");
        builder.UseSetting(SettingOf(nameof(AuthentikOptions.ClientId)), "crawlstone");
        builder.UseSetting(SettingOf(nameof(AuthentikOptions.ClientSecret)), "test-client-secret");
        builder.UseSetting(SettingOf(nameof(AuthentikOptions.RequiredGroup)), RequiredGroup);
        builder.UseSetting($"{Certificate}:{nameof(KeyCertificate.Pkcs12)}", TestCertificates.CreatePkcs12());
        builder.UseSetting($"{Certificate}:{nameof(KeyCertificate.Password)}", TestCertificates.Password);

        // The provider's metadata, so no test asks an identity provider for it
        builder.ConfigureServices(services =>
            services.Configure<OpenIdConnectOptions>(AuthenticationSchemes.IdentityProvider, DescribeProvider));
    }

    private static string SettingOf(string name) => $"{AuthentikOptions.Section}:{name}";

    private static void DescribeProvider(OpenIdConnectOptions options) =>
        options.Configuration = new OpenIdConnectConfiguration
        {
            AuthorizationEndpoint = AuthorizationEndpoint
        };
}
