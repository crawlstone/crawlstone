using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Features.Fetching;

public class FetchingSettingsTests : UnitTestBase
{
    [Theory]
    [InlineData(null, "http://proxy.example:3128", "http://proxy.example:3128/")]
    [InlineData(null, "proxy.example:3128", "http://proxy.example:3128/")]
    [InlineData("https://chosen.example", "http://proxy.example:3128", "https://chosen.example/")]
    [InlineData("", "", null)]
    [InlineData(null, null, null)]
    public void Given_A_Setting_Or_The_Variable_The_System_Proxy_Is_Read(
        string? setting, string? variable, string? expected)
    {
        // Act
        var options = OptionsWith<EgressOptions>(new Dictionary<string, string?>
        {
            ["HTTPS_PROXY"] = variable,
            ["Crawlstone:Egress:SystemProxy"] = setting
        });

        // Assert
        options.SystemProxyAddress?.AbsoluteUri.Should().Be(expected);
    }

    [Theory]
    [InlineData("socks5://proxy.example:1080")]
    [InlineData("not a proxy")]
    [InlineData("http://")]
    public void Given_Something_That_Is_No_Proxy_The_Setting_Is_Refused(string setting)
    {
        // Arrange
        var read = () => OptionsWith<EgressOptions>(new Dictionary<string, string?>
        {
            ["Crawlstone:Egress:SystemProxy"] = setting
        });

        // Act & Assert
        read.Should().Throw<OptionsValidationException>();
    }

    [Theory]
    [InlineData("RobotsAgent", "Crawlstone Bot")]
    [InlineData("RobotsAgent", "")]
    [InlineData("UserAgent", "Crawlstone\r\nX-Smuggled: 1")]
    [InlineData("UserAgent", "Crawlstone\n")]
    [InlineData("AcceptLanguage", "de\nX-Smuggled: 1")]
    [InlineData("HostConcurrency", "0")]
    [InlineData("HostDelayMs", "-1")]
    [InlineData("ConnectTimeoutSeconds", "0")]
    [InlineData("MaxBodyMegabytes", "501")]
    [InlineData("AllowedPrivateHosts:0", "http://a.example")]
    [InlineData("AllowedPrivateHosts:0", "a.example:0")]
    [InlineData("AllowedPrivateHosts:0", "a.example:65536")]
    [InlineData("AllowedPrivateHosts:0", " ")]
    [InlineData("RefusedAddresses:0", "shop.example")]
    [InlineData("RefusedAddresses:0", "203.0.113.0/33")]
    public void Given_A_Value_That_Can_Not_Work_The_Setting_Is_Refused(string name, string value)
    {
        // Arrange
        var read = () => OptionsWith<FetchingOptions>(new Dictionary<string, string?>
        {
            [$"Crawlstone:Fetching:{name}"] = value
        });

        // Act & Assert
        read.Should().Throw<OptionsValidationException>();
    }

    private static T OptionsWith<T>(Dictionary<string, string?> settings) where T : class
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        using var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddFetching()
            .AddRuntimeSettings(typeof(FetchingOptions).Assembly)
            .BuildServiceProvider();

        return services.GetRequiredService<IOptions<T>>().Value;
    }
}
