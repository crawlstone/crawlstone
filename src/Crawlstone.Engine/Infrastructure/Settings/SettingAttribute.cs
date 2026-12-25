namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// Describes one setting of a `[RuntimeSettings]` class: a bool, int, double, string, enum or string array.
/// Its rules stand in the `SettingsValidator` of the class.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SettingAttribute(string label, string help) : Attribute
{
    public string Label { get; } = label;

    public string Help { get; } = help;

    public string? Unit { get; init; }

    // Encrypted where it is stored and never shown again; strings only
    public bool Secret { get; init; }
}
