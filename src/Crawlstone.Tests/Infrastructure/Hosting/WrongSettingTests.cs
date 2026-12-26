using Crawlstone.Tests.Infrastructure.DataProtection.Support;
using Crawlstone.Tests.Infrastructure.Hosting.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace Crawlstone.Tests.Infrastructure.Hosting;

/// <summary>A wrong bootstrap setting stops the start with a sentence that names it, before the database is asked.</summary>
public class WrongSettingTests : UnitTestBase
{
    [Theory]
    [InlineData("ConnectionStrings:Crawlstone", "", "is not set")]
    [InlineData("ConnectionStrings:Crawlstone", "Host=database.invalid;Password=half;of-it", "in quotes")]
    [InlineData("Crawlstone:PublicUrl", "crawlstone.example.com", "https")]
    [InlineData("Crawlstone:Shutdown:GracePeriod", "30", "00:00:30")]
    [InlineData("Crawlstone:Shutdown:GracePeriod", "soon", "00:00:30")]
    [InlineData("Crawlstone:Shutdown:GracePeriod", "-00:00:30", "00:00:30")]
    [InlineData("Crawlstone:Shutdown:GracePeriod", "01:00:00", "00:10:00")]
    [InlineData("Crawlstone:Shutdown:GracePeriod", "00:00:31", "CRAWLSTONE_STOP_SECONDS")]
    [InlineData("Crawlstone:Shutdown:KilledAfterSeconds", "45s", "CRAWLSTONE_STOP_SECONDS")]
    [InlineData("Crawlstone:OpenIdConnect:Authority", "", "https://")]
    [InlineData("Crawlstone:OpenIdConnect:Authority", "http://auth.example.test/application/o/crawlstone/", "https://")]
    [InlineData("Crawlstone:OpenIdConnect:Authority", "auth.example.test", "https://")]
    [InlineData(
        "Crawlstone:OpenIdConnect:Authority",
        "https://auth.example.test/.well-known/openid-configuration",
        ".well-known")]
    [InlineData("Crawlstone:OpenIdConnect:ClientId", "", "is not set")]
    [InlineData("Crawlstone:OpenIdConnect:ClientSecret", "", "is not set")]
    [InlineData("Crawlstone:OpenIdConnect:RequiredGroup", " ", "is not set")]
    [InlineData("Crawlstone:OpenIdConnect:GroupsClaim", " ", "is not set")]
    [InlineData("Crawlstone:OpenIdConnect:Scope", "profile email", "openid")]
    [InlineData("Crawlstone:DevelopmentSignIn", "true", "outside Development")]
    [InlineData("Crawlstone:DevelopmentSignIn", "yes", "true or false")]
    [InlineData("Crawlstone:DataProtection:Certificate:Pkcs12", "", "is not set")]
    [InlineData("Crawlstone:DataProtection:Certificate:Password", "wrong", "password is wrong")]
    [InlineData("Crawlstone:DataProtection:LostCertificates:0", "the old one", "40")]
    [InlineData("Crawlstone:ForwardedHeaders:KnownProxies:0", "traefik", "KnownProxies")]
    [InlineData("Crawlstone:ForwardedHeaders:KnownNetworks:0", "10.0.1.0", "10.0.1.0/24")]
    [InlineData("Crawlstone:ForwardedHeaders:KnownNetworks:0", "0.0.0.0/0", "anyone")]
    [InlineData("Crawlstone:ForwardedHeaders:KnownNetworks:0", "::/0", "anyone")]
    [InlineData("Crawlstone:Egress:SystemProxy", "socks5://proxy:1080", "http")]
    [InlineData("OTEL_EXPORTER_OTLP_ENDPOINT", "collector:4317", "http://")]
    [InlineData("OTEL_EXPORTER_OTLP_PROTOCOL", "http/json", "grpc")]
    [InlineData("OTEL_EXPORTER_OTLP_METRICS_ENDPOINT", "collector:4317", "http://")]
    [InlineData("Logging:LogLevel:Default", "Warn", "Warning")]
    [InlineData("CHROME_PATH", "/nowhere/chrome", "CHROME_PATH")]
    [InlineData("Crawlstone:Browser:Sandbox", "yes", "auto, on or off")]
    [InlineData("Crawlstone:Jobs:Workers", "many", "Crawlstone:Jobs:Workers")]
    public async Task Given_A_Wrong_Setting_The_Start_Stops_And_Names_It(string setting, string value, string advice)
    {
        // Act
        var reason = await FailStartAsync(setting, value);

        // Assert
        reason.Should().Contain(NameOf(setting));
        reason.Should().Contain(advice);
        reason.Should().NotContain("of-it");
    }

    [Fact]
    public async Task Given_A_Setting_Out_Of_Range_The_Start_Stops_And_Names_Its_Key()
    {
        // Act
        var reason = await FailStartAsync("Crawlstone:Jobs:Workers", "0");

        // Assert
        reason.Should().Contain("Crawlstone:Jobs:Workers must be between 1 and 64.");
    }

    private static async Task<string> FailStartAsync(string setting, string value)
    {
        await using var factory = new FailingStartFactory()
            .WithWebHostBuilder(builder => Configure(builder, setting, value));

        return Record.Exception(() => factory.Server)?.ToString() ?? "";
    }

    // A list and a certificate are named as a whole
    private static string NameOf(string setting) => setting.Replace(":0", "").Replace("Certificate:Password", "Certificate");

    // All that production needs, but for the one that is wrong
    private static void Configure(IWebHostBuilder builder, string setting, string value)
    {
        builder.UseEnvironment(Environments.Production);
        builder.UseSetting("ConnectionStrings:Crawlstone", "Host=database.invalid");
        builder.UseSetting("Crawlstone:OpenIdConnect:Authority", "https://identity.example/crawlstone");
        builder.UseSetting("Crawlstone:OpenIdConnect:ClientId", "crawlstone");
        builder.UseSetting("Crawlstone:OpenIdConnect:ClientSecret", "test-client-secret");
        builder.UseSetting("Crawlstone:DataProtection:Certificate:Pkcs12", TestCertificates.CreatePkcs12());
        builder.UseSetting("Crawlstone:DataProtection:Certificate:Password", TestCertificates.Password);
        builder.UseSetting("Crawlstone:Shutdown:KilledAfterSeconds", "45");
        builder.UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", "http://collector.invalid:4317");
        builder.UseSetting(setting, value);
    }
}
