using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings;

public class SettingsOverlayTests : UnitTestBase
{
    private SettingsTestData Settings => Data.Of<SettingsTestData>();

    [Fact]
    public void Given_No_Configuration_The_Classs_Default_Applies()
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        var options = sample.Monitor.CurrentValue;

        // Assert
        options.DelayMs.Should().Be(250);
    }

    [Fact]
    public void Given_A_Configured_Value_It_Replaces_The_Default()
    {
        // Arrange
        using var sample = new SampleSection((SampleOptions.DelayPath, "500"));

        // Act
        var options = sample.Monitor.CurrentValue;

        // Assert
        options.DelayMs.Should().Be(500);
    }

    [Fact]
    public void Given_An_Override_It_Replaces_The_Configured_Value()
    {
        // Arrange
        using var sample = new SampleSection((SampleOptions.DelayPath, "500"));

        // Act
        sample.Overlay.Apply([Override(SampleOptions.DelayPath, "750")]);

        // Assert
        sample.Monitor.CurrentValue.DelayMs.Should().Be(750);
    }

    [Fact]
    public void Given_An_Override_Removed_The_Configured_Value_Applies_Again()
    {
        // Arrange
        using var sample = new SampleSection((SampleOptions.DelayPath, "500"));
        sample.Overlay.Apply([Override(SampleOptions.DelayPath, "750")]);

        // Act
        sample.Overlay.Apply([]);

        // Assert
        sample.Monitor.CurrentValue.DelayMs.Should().Be(500);
    }

    [Fact]
    public void Given_A_Configured_List_It_Replaces_The_Default_One()
    {
        // Arrange
        using var sample = new SampleSection(($"{SampleOptions.HostsPath}:0", Settings.Hosts[0]));

        // Act
        var options = sample.Monitor.CurrentValue;

        // Assert
        options.Hosts.Should().Equal(Settings.Hosts[0]);
    }

    [Fact]
    public void Given_A_Shorter_List_It_Replaces_The_Whole_Configured_One()
    {
        // Arrange
        using var sample = new SampleSection(
            ($"{SampleOptions.HostsPath}:0", Settings.Hosts[0]),
            ($"{SampleOptions.HostsPath}:1", Settings.Hosts[1]));

        // Act
        sample.Overlay.Apply([Override(SampleOptions.HostsPath, "")]);

        // Assert
        sample.Monitor.CurrentValue.Hosts.Should().BeEmpty();
    }

    [Fact]
    public void A_Change_Is_Announced_To_The_Monitors()
    {
        // Arrange
        using var sample = new SampleSection();
        var announced = new List<int>();
        using var listening = sample.Monitor.OnChange(options => announced.Add(options.DelayMs));

        // Act
        sample.Overlay.Apply([Override(SampleOptions.DelayPath, "750")]);

        // Assert
        announced.Should().Equal(750);
    }

    [Fact]
    public void Given_The_Same_Overrides_Again_Nothing_Is_Announced()
    {
        // Arrange
        using var sample = new SampleSection();
        sample.Overlay.Apply([Override(SampleOptions.DelayPath, "750")]);

        var announced = new List<int>();
        using var listening = sample.Monitor.OnChange(options => announced.Add(options.DelayMs));

        // Act
        sample.Overlay.Apply([Override(SampleOptions.DelayPath, "750")]);

        // Assert
        announced.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Listener_That_Throws_The_Override_Applies()
    {
        // Arrange
        using var sample = new SampleSection();
        using var listening = sample.Monitor.OnChange(_ => throw new InvalidOperationException("broken listener"));

        // Act
        sample.Overlay.Apply([Override(SampleOptions.DelayPath, "750")]);

        // Assert
        sample.Monitor.CurrentValue.DelayMs.Should().Be(750);
    }

    [Theory]
    [InlineData("60001", "Delay must be between 0 and 60000.")]
    [InlineData("soon", "Delay must be a whole number.")]
    public void Given_An_Override_That_Is_Not_Accepted_It_Is_Refused_With_The_Reason(string text, string reason)
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        var refused = sample.Overlay.Apply([Override(SampleOptions.DelayPath, text)]);

        // Assert
        refused.Should().ContainKey(SampleOptions.DelayPath);
        refused[SampleOptions.DelayPath].Should().Equal(reason);
        sample.Monitor.CurrentValue.DelayMs.Should().Be(250);
    }

    [Fact]
    public void Given_One_Refused_Override_The_Others_Of_Its_Section_Apply()
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        sample.Overlay.Apply(
        [
            Override(SampleOptions.DelayPath, "60001"),
            Override(SampleOptions.ModePath, "Never")
        ]);

        // Assert
        sample.Monitor.CurrentValue.Mode.Should().Be(SampleMode.Never);
    }

    [Theory]
    [InlineData(30, 40)]
    [InlineData(-5, -2)]
    public void Given_Overrides_Valid_Only_Together_Beside_A_Refused_One_They_Apply(int low, int high)
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        var refused = sample.Overlay.Apply(
        [
            Override(SampleOptions.LowPath, $"{low}"),
            Override(SampleOptions.DelayPath, "60001"),
            Override(SampleOptions.HighPath, $"{high}")
        ]);

        // Assert
        refused.Keys.Should().Equal(SampleOptions.DelayPath);
        sample.Monitor.CurrentValue.Low.Should().Be(low);
        sample.Monitor.CurrentValue.High.Should().Be(high);
    }

    [Fact]
    public void Given_Several_Refused_Overrides_The_Others_Of_Their_Section_Apply()
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        var refused = sample.Overlay.Apply(
        [
            Override(SampleOptions.DelayPath, "60001"),
            Override(SampleOptions.LowPath, "30"),
            Override(SampleOptions.UrlPath, "nowhere"),
            Override(SampleOptions.HighPath, "40")
        ]);

        // Assert
        refused.Keys.Should().BeEquivalentTo(SampleOptions.DelayPath, SampleOptions.UrlPath);
        sample.Monitor.CurrentValue.Low.Should().Be(30);
    }

    [Fact]
    public void Given_Two_Overrides_That_Contradict_Each_Other_The_Newer_One_Applies()
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        var refused = sample.Overlay.Apply(
        [
            Override(SampleOptions.HighPath, "10"),
            Override(SampleOptions.LowPath, "15")
        ]);

        // Assert
        refused.Keys.Should().Equal(SampleOptions.LowPath);
        sample.Monitor.CurrentValue.High.Should().Be(10);
    }

    [Fact]
    public void Given_A_Rule_Of_Nested_Options_An_Override_That_Breaks_It_Is_Refused()
    {
        // Arrange
        using var sample = new SampleSection((SampleOptions.ApiKeyPath, Settings.Secret));

        // Act
        var refused = sample.Overlay.Apply([Override(SampleOptions.UrlPath, "http://provider.example")]);

        // Assert
        refused[SampleOptions.UrlPath].Should().Equal("An API key needs an https base URL.");
    }

    [Fact]
    public void Given_An_Override_Of_A_Setting_No_Longer_There_It_Is_Ignored()
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        var refused = sample.Overlay.Apply([Override("Sample:Removed", "1"), Override("Gone:Removed", "1")]);

        // Assert
        refused.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Configured_Value_That_Is_Not_Accepted_The_Startup_Validation_Fails()
    {
        // Arrange
        using var sample = new SampleSection((SampleOptions.UrlPath, "nowhere"));

        // Act
        var validate = () => sample.StartupValidator.ValidateAsync(Ct);

        // Assert
        await validate.Should().ThrowAsync<OptionsValidationException>().WithMessage("*Base URL*");
    }

    [Fact]
    public async Task Given_A_Validator_That_Quotes_The_Secret_The_Failure_Does_Not()
    {
        // Arrange
        using var sample = new SampleSection((SampleOptions.ApiKeyPath, Settings.Secret.Invalid));

        // Act
        var validate = () => sample.StartupValidator.ValidateAsync(Ct);

        // Assert
        await validate.Should().ThrowAsync<OptionsValidationException>().WithMessage("The key *** is not accepted.");
    }

    [Fact]
    public void Given_A_Secret_Override_The_Configurations_Debug_View_Does_Not_Hold_It()
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        sample.Overlay.Apply([Override(SampleOptions.ApiKeyPath, Settings.Secret)]);

        // Assert
        sample.Monitor.CurrentValue.Provider.ApiKey.Should().Be(Settings.Secret.Default);
        sample.Configuration.GetDebugView().Should().NotContain(Settings.Secret.Default);
    }

    private static SettingOverride Override(string path, string text) => new(path, text);
}
