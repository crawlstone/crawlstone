using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Features.Settings.Pages;

// How a setting's stored text reads to a person
public static class SettingWords
{
    public static string LabelOf(SettingDefinition setting) =>
        setting.Unit is { } unit
            ? $"{setting.Label} ({unit})"
            : setting.Label;

    public static string DefaultOf(SettingDefinition setting, string value) =>
        setting.Kind switch
        {
            _ when value.Length == 0 => "empty",
            SettingKind.Switch => ValueOf(value),
            SettingKind.List => value.Replace("\n", ", "),
            _ => value
        };

    public static string ValueOf(string value) =>
        value switch
        {
            "true" => "On",
            "false" => "Off",
            _ => value
        };

    public static string ProblemOf(SettingProblem problem) =>
        problem is SettingProblem.MustBeEnteredAgain
            ? "Must be entered again. The key that encrypted it is lost."
            : "The stored value is no longer accepted, so the default applies.";

    // Safe as an element's id and in a selector
    public static string IdOf(SettingDefinition setting) =>
        $"setting-{setting.Path.Replace(':', '-').ToLowerInvariant()}";
}
