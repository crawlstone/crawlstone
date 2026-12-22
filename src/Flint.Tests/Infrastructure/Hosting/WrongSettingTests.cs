using Flint.Infrastructure.Hosting;
using Flint.Tests.Infrastructure.DataProtection.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace Flint.Tests.Infrastructure.Hosting;

/// <summary>A wrong bootstrap setting stops the start with a sentence that names it, before the database is asked.</summary>
public class WrongSettingTests : UnitTestBase
{
    [Theory]
    [InlineData("ConnectionStrings:Flint", "", "is not set")]
    [InlineData("ConnectionStrings:Flint", "Host=database.invalid;Password=half;of-it", "in quotes")]
    [InlineData("Flint:PublicUrl", "flint.example.com", "https")]
    [InlineData("Flint:Shutdown:GracePeriod", "30", "00:00:30")]
    [InlineData("Flint:Shutdown:GracePeriod", "soon", "00:00:30")]
    [InlineData("Flint:Shutdown:GracePeriod", "-00:00:30", "00:00:30")]
    [InlineData("Flint:Shutdown:GracePeriod", "01:00:00", "00:10:00")]
    [InlineData("Flint:Shutdown:GracePeriod", "00:00:31", "FLINT_STOP_SECONDS")]
    [InlineData("Flint:Shutdown:KilledAfterSeconds", "45s", "FLINT_STOP_SECONDS")]
    [InlineData("Flint:Authentik:Authority", "", "https://")]
    [InlineData("Flint:Authentik:Authority", "http://auth.example.test/application/o/flint/", "https://")]
    [InlineData("Flint:Authentik:Authority", "auth.example.test", "https://")]
    [InlineData(
        "Flint:Authentik:Authority", "https://auth.example.test/.well-known/openid-configuration", ".well-known")]
    [InlineData("Flint:Authentik:ClientId", "", "is not set")]
    [InlineData("Flint:Authentik:ClientSecret", "", "is not set")]
    [InlineData("Flint:Authentik:RequiredGroup", " ", "is not set")]
    [InlineData("Flint:Authentik:Scope", "profile email", "openid")]
    [InlineData("Flint:DevelopmentSignIn", "true", "outside Development")]
    [InlineData("Flint:DevelopmentSignIn", "yes", "true or false")]
    [InlineData("Flint:DataProtection:Certificate:Pkcs12", "", "is not set")]
    [InlineData("Flint:DataProtection:Certificate:Password", "wrong", "password is wrong")]
    [InlineData("Flint:DataProtection:LostCertificates:0", "the old one", "40")]
    [InlineData("Flint:ForwardedHeaders:KnownProxies:0", "traefik", "KnownProxies")]
    [InlineData("Flint:ForwardedHeaders:KnownNetworks:0", "10.0.1.0", "10.0.1.0/24")]
    [InlineData("Flint:ForwardedHeaders:KnownNetworks:0", "0.0.0.0/0", "anyone")]
    [InlineData("Flint:ForwardedHeaders:KnownNetworks:0", "::/0", "anyone")]
    [InlineData("Flint:Egress:SystemProxy", "socks5://proxy:1080", "http")]
    [InlineData("OTEL_EXPORTER_OTLP_ENDPOINT", "collector:4317", "http://")]
    [InlineData("OTEL_EXPORTER_OTLP_PROTOCOL", "http/json", "grpc")]
    [InlineData("OTEL_EXPORTER_OTLP_METRICS_ENDPOINT", "collector:4317", "http://")]
    [InlineData("Logging:LogLevel:Default", "Warn", "Warning")]
    [InlineData("CHROME_PATH", "/nowhere/chrome", "CHROME_PATH")]
    [InlineData("Flint:Browser:Sandbox", "yes", "auto, on or off")]
    [InlineData("Flint:Jobs:Workers", "0", "Pages at once")]
    [InlineData("Flint:Jobs:Workers", "many", "Flint:Jobs:Workers")]
    public async Task Given_A_Wrong_Setting_The_Start_Stops_And_Names_It(string setting, string value, string advice)
    {
        // Arrange
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => Configure(builder, setting, value));

        // Act
        var failure = Record.Exception(() => factory.Server);
        var reason = failure is null ? "" : StartFailure.ReasonOf(failure);

        // Assert
        reason.Should().Contain(NameOf(setting));
        reason.Should().Contain(advice);
        reason.Should().NotContain("of-it");
    }

    // A list and a certificate are named as a whole
    private static string NameOf(string setting) => setting.Replace(":0", "").Replace("Certificate:Password", "Certificate");

    // All that production needs, but for the one that is wrong
    private static void Configure(IWebHostBuilder builder, string setting, string value)
    {
        builder.UseEnvironment(Environments.Production);
        builder.UseSetting("ConnectionStrings:Flint", "Host=database.invalid");
        builder.UseSetting("Flint:Authentik:Authority", "https://identity.example/flint");
        builder.UseSetting("Flint:Authentik:ClientId", "flint");
        builder.UseSetting("Flint:Authentik:ClientSecret", "test-client-secret");
        builder.UseSetting("Flint:DataProtection:Certificate:Pkcs12", TestCertificates.CreatePkcs12());
        builder.UseSetting("Flint:DataProtection:Certificate:Password", TestCertificates.Password);
        builder.UseSetting("Flint:Shutdown:KilledAfterSeconds", "45");
        builder.UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", "http://collector.invalid:4317");
        builder.UseSetting(setting, value);
    }
}
