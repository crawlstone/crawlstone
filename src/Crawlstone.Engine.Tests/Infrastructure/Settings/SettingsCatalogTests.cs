using System.Reflection;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings;

public class SettingsCatalogTests : UnitTestBase
{
    public static TheoryData<Type> Sections { get; } =
    [
        .. typeof(RuntimeSettingsAttribute).Assembly
            .GetTypes()
            .Where(type => type.IsDefined(typeof(RuntimeSettingsAttribute)))
    ];

    [Theory]
    [MemberData(nameof(Sections))]
    public void Every_Setting_Of_The_App_Has_A_Label_And_Help(Type type)
    {
        // Act
        var section = SettingsSection.Of(type);

        // Assert
        section.Settings.Should().NotBeEmpty();
        section.Settings.Should().OnlyContain(setting => setting.Label.Length > 0 && setting.Help.EndsWith('.'));
    }

    [Theory]
    [MemberData(nameof(Sections))]
    public void Every_Property_Of_The_Apps_Settings_Is_A_Setting_Or_Holds_Some(Type type)
    {
        // Arrange
        var section = SettingsSection.Of(type);

        // Act
        var forgotten = type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => !section.Settings.Any(setting => IsAtOrBelow(setting, $"{section.Name}:{property.Name}")))
            .ToList();

        // Assert
        forgotten.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(Sections))]
    public void Every_Default_Of_The_Apps_Settings_Is_Accepted(Type type)
    {
        // Arrange
        var options = Activator.CreateInstance(type)!;

        // Act
        var problems = ProblemsOf(type, options);

        // Assert
        problems.Should().BeEmpty();
    }

    // What stands under a field when a value is refused: words of Crawlstone, never a pattern or a name from the code
    [Theory]
    [MemberData(nameof(Sections))]
    public void Every_Refusal_Of_The_Apps_Settings_Is_Said_In_Words(Type type)
    {
        // Act
        var problems = SettingsSection.Of(type).Settings.SelectMany(setting => RefusalsOf(type, setting));

        // Assert
        problems.Should().OnlyContain(problem =>
            problem.EndsWith('.')
            && !problem.Contains("regular expression")
            && !problem.Contains("The field")
            && !problem.Contains(" field ")
            && !problem.Contains('^'));
    }

    [Theory]
    [InlineData(
        nameof(FetchingOptions.AcceptLanguage), "de-ä", "Languages takes plain letters, digits and signs, no accents.")]
    [InlineData(nameof(FetchingOptions.AcceptLanguage), "", "Languages can't be empty.")]
    [InlineData(
        nameof(FetchingOptions.UserAgent), "Crawlstone ä",
        "User agent takes plain letters, digits and signs, no accents.")]
    [InlineData(
        nameof(FetchingOptions.RobotsAgent), "Bot 1", "Name in robots.txt takes letters, hyphens and underscores.")]
    [InlineData(nameof(FetchingOptions.HostDelayMs), "-1", "Gap per host must be between 0 and 60000.")]
    [InlineData(
        nameof(FetchingOptions.AllowedPrivateHosts), "a b", "Allowed private hosts takes host names or host:port.")]
    public void Given_A_Refused_Value_The_Problem_Says_What_Is_Taken(string name, string value, string problem)
    {
        // Arrange
        var setting = SettingsSection.Of(typeof(FetchingOptions)).Find($"Fetching:{name}")!;

        // Act
        var problems = ProblemsWith(typeof(FetchingOptions), setting, value);

        // Assert
        problems.Should().Equal(problem);
    }

    // Values that between them break every kind of rule there is
    private static IEnumerable<string> RefusalsOf(Type type, SettingDefinition setting)
    {
        string[] values = ["", "ä b", "-999999999", "999999999", "ftp://a b?c#d", new('x', 5_000), "1\n1\n1"];

        return values
            .SelectMany(value => ProblemsWith(type, setting, value))
            .Append(setting.NotAccepted);
    }

    private static IEnumerable<string> ProblemsWith(Type type, SettingDefinition setting, string value)
    {
        var options = Activator.CreateInstance(type)!;
        if (!setting.TryWrite(options, value)) return [];

        return ProblemsOf(type, options);
    }

    // By the validator the app registers, so a section without one fails here
    private static IEnumerable<string> ProblemsOf(Type type, object options)
    {
        using var services = new ServiceCollection()
            .AddRuntimeSettings(type.Assembly)
            .BuildServiceProvider();

        var validator = (IValidator)services.GetRequiredService(typeof(IValidator<>).MakeGenericType(type));
        var result = validator.Validate(new ValidationContext<object>(options));

        return [.. result.Errors.Select(error => error.ErrorMessage)];
    }

    [Fact]
    public void A_Setting_Is_Described_By_Its_Property()
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        var setting = sample.Catalog.Find(SampleOptions.DelayPath)!;

        // Assert
        setting.Label.Should().Be("Delay");
        setting.Unit.Should().Be("ms");
        setting.Kind.Should().Be(SettingKind.WholeNumber);
        setting.IsSecret.Should().BeFalse();
    }

    [Fact]
    public void Given_A_Choice_Its_Names_Are_Listed()
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        var setting = sample.Catalog.Find(SampleOptions.ModePath)!;

        // Assert
        setting.Choices.Should().Equal("Auto", "Always", "Never");
    }

    [Fact]
    public void Given_Nested_Options_The_Path_Holds_Their_Name()
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        var setting = sample.Catalog.Find("Sample:Provider:ApiKey");

        // Assert
        setting!.IsSecret.Should().BeTrue();
    }

    [Theory]
    [InlineData("Sample:Missing")]
    [InlineData("Missing:DelayMs")]
    [InlineData("")]
    public void Given_An_Unknown_Path_Nothing_Is_Found(string path)
    {
        // Arrange
        using var sample = new SampleSection();

        // Act
        var setting = sample.Catalog.Find(path);

        // Assert
        setting.Should().BeNull();
    }

    [Fact]
    public void Given_A_Setting_Without_A_Setter_It_Is_Refused_By_Name()
    {
        // Arrange
        var property = typeof(ReadOnlySetting).GetProperty(nameof(ReadOnlySetting.Fixed))!;

        // Act
        var define = () => new SettingDefinition("Sample:Fixed", [], property);

        // Assert
        define.Should().Throw<InvalidOperationException>()
            .WithMessage("The setting Sample:Fixed needs a public setter");
    }

    [Fact]
    public void The_Retention_Settings_Are_Registered_By_Their_Attribute()
    {
        // Act
        var section = SettingsSection.Of(typeof(RetentionOptions));

        // Assert
        section.Settings
            .Select(setting => setting.Path)
            .Should().Equal("Retention:RequestLogDays", "Retention:FileHours", "Retention:AuditDays");
    }

    private static bool IsAtOrBelow(SettingDefinition setting, string path) =>
        setting.Path == path || setting.Path.StartsWith($"{path}:", StringComparison.Ordinal);
}
