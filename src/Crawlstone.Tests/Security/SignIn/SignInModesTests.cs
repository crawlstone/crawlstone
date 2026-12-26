using Crawlstone.Security.Options;
using Crawlstone.Security.SignIn;
using Crawlstone.Security.ValueObjects;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

namespace Crawlstone.Tests.Security.SignIn;

public class SignInModesTests : UnitTestBase
{
    private const string AuthoritySetting = $"{AuthentikOptions.Section}:{nameof(AuthentikOptions.Authority)}";

    private const string GroupSetting = $"{AuthentikOptions.Section}:{nameof(AuthentikOptions.RequiredGroup)}";

    [Fact]
    public void Given_Development_With_The_Switch_On_And_No_Authentik_The_Fake_Admin_Signs_In()
    {
        // Arrange
        var configuration = ConfigurationOf((SignInModes.DevelopmentSwitch, "true"), (GroupSetting, "admins"));

        // Act
        var mode = SignInModes.ModeOf(configuration, EnvironmentOf(Environments.Development));

        // Assert
        mode.Should().Be(SignInMode.Development);
    }

    [Fact]
    public void Given_Development_With_Authentik_Settings_Authentik_Signs_In_Despite_The_Switch()
    {
        // Arrange
        var configuration = ConfigurationOf(
            (SignInModes.DevelopmentSwitch, "true"),
            (AuthoritySetting, "https://identity.example/crawlstone"));

        // Act
        var mode = SignInModes.ModeOf(configuration, EnvironmentOf(Environments.Development));

        // Assert
        mode.Should().Be(SignInMode.Authentik);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public void Given_The_Switch_Off_Authentik_Signs_In(string environment)
    {
        // Arrange
        var configuration = ConfigurationOf();

        // Act
        var mode = SignInModes.ModeOf(configuration, EnvironmentOf(environment));

        // Assert
        mode.Should().Be(SignInMode.Authentik);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Test")]
    public void Given_The_Switch_On_Outside_Development_It_Throws(string environment)
    {
        // Arrange
        var configuration = ConfigurationOf((SignInModes.DevelopmentSwitch, "true"));

        // Act
        var choosing = () => SignInModes.ModeOf(configuration, EnvironmentOf(environment));

        // Assert
        choosing.Should().Throw<InvalidOperationException>().WithMessage($"{SignInModes.DevelopmentSwitch}*");
    }

    private static IConfiguration ConfigurationOf(params (string Key, string Value)[] settings) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, string? (setting) => setting.Value))
            .Build();

    private static HostingEnvironment EnvironmentOf(string name) =>
        new()
        {
            EnvironmentName = name
        };
}
