using Crawlstone.Tests.Common.Shutdown.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace Crawlstone.Tests.Common.Shutdown;

// A wrong bootstrap setting stops the start with a sentence that names it, before the database is asked
public class WrongSettingTests : UnitTestBase
{
    [Theory]
    [InlineData("Database:ConnectionString", "", "is not set")]
    [InlineData("Database:ConnectionString", "Host=database.invalid;Password=half;of-it", "in quotes")]
    [InlineData("Server:PublicUrl", "crawlstone.example.com", "https")]
    [InlineData("Server:ShutdownGracePeriod", "30", "00:00:30")]
    [InlineData("Server:ShutdownGracePeriod", "soon", "00:00:30")]
    [InlineData("Server:ShutdownGracePeriod", "-00:00:30", "00:00:30")]
    [InlineData("Server:ShutdownGracePeriod", "01:00:00", "00:10:00")]
    [InlineData("Server:ShutdownGracePeriod", "00:00:31", "CRAWLSTONE_STOP_SECONDS")]
    [InlineData("Server:KilledAfterSeconds", "45s", "CRAWLSTONE_STOP_SECONDS")]
    [InlineData("Oidc:Authority", "", "https://")]
    [InlineData("Oidc:Authority", "http://auth.example.test/application/o/crawlstone/", "https://")]
    [InlineData("Oidc:Authority", "auth.example.test", "https://")]
    [InlineData(
        "Oidc:Authority",
        "https://auth.example.test/.well-known/openid-configuration",
        ".well-known")]
    [InlineData("Oidc:ClientId", "", "is not set")]
    [InlineData("Oidc:ClientSecret", "", "is not set")]
    [InlineData("Oidc:RequiredGroup", " ", "is not set")]
    [InlineData("Oidc:GroupsClaim", " ", "is not set")]
    [InlineData("Oidc:Scope", "profile email", "openid")]
    [InlineData("Development:SignIn", "true", "outside Development")]
    [InlineData("Development:SignIn", "yes", "true or false")]
    [InlineData("Encryption:Key", "", "is not set")]
    [InlineData("Encryption:Key", "too-short", "at least 32")]
    [InlineData("Encryption:PreviousKeys:0", "too-short", "at least 32")]
    [InlineData("Encryption:LostKeys:0", "the old one", "16")]
    [InlineData("Encryption:Certificate", "no-certificate", "PKCS#12")]
    [InlineData("Encryption:LostCertificates:0", "the old one", "40")]
    [InlineData("Admin:Password", "too-short", "12")]
    [InlineData("Admin:Username", " ", "1 to 100")]
    [InlineData("Server:TrustedProxies:0", "traefik", "TrustedProxies")]
    [InlineData("Server:TrustedNetworks:0", "10.0.1.0", "10.0.1.0/24")]
    [InlineData("Server:TrustedNetworks:0", "0.0.0.0/0", "anyone")]
    [InlineData("Server:TrustedNetworks:0", "::/0", "anyone")]
    [InlineData("Fetch:SystemProxy", "socks5://proxy:1080", "http")]
    [InlineData("OTEL_EXPORTER_OTLP_ENDPOINT", "collector:4317", "http://")]
    [InlineData("OTEL_EXPORTER_OTLP_PROTOCOL", "http/json", "grpc")]
    [InlineData("OTEL_EXPORTER_OTLP_METRICS_ENDPOINT", "collector:4317", "http://")]
    [InlineData("Logging:LogLevel:Default", "Warn", "Warning")]
    [InlineData("CHROME_PATH", "/nowhere/chrome", "CHROME_PATH")]
    [InlineData("Browser:Sandbox", "yes", "auto, on or off")]
    [InlineData("Jobs:Workers", "many", "Jobs:Workers")]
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
        var reason = await FailStartAsync("Jobs:Workers", "0");

        // Assert
        reason.Should().Contain("Jobs:Workers must be between 1 and 64.");
    }

    private static async Task<string> FailStartAsync(string setting, string value)
    {
        await using var factory = new FailingStartFactory()
            .WithWebHostBuilder(builder => Configure(builder, setting, value));

        return Record.Exception(() => factory.Server)?.ToString() ?? "";
    }

    // Some lists are named as a whole
    private static string NameOf(string setting) => setting.Replace(":0", "");

    // All that production needs, but for the one that is wrong
    private static void Configure(IWebHostBuilder builder, string setting, string value)
    {
        builder.UseEnvironment(Environments.Production);
        builder.UseSetting("Database:ConnectionString", "Host=database.invalid");
        builder.UseSetting("Oidc:Authority", "https://identity.example/crawlstone");
        builder.UseSetting("Oidc:ClientId", "crawlstone");
        builder.UseSetting("Oidc:ClientSecret", "test-client-secret");
        builder.UseSetting("Encryption:Key", "a-random-text-of-at-least-32-characters");
        builder.UseSetting("Server:KilledAfterSeconds", "45");
        builder.UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", "http://collector.invalid:4317");
        builder.UseSetting(setting, value);
    }
}
