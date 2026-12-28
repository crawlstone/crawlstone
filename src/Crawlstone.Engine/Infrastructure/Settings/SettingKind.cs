namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// What a setting holds, which decides how it is entered.
/// </summary>
public enum SettingKind
{
    /// <summary>
    /// Any text.
    /// </summary>
    Text,

    /// <summary>
    /// A text that is stored encrypted and never shown again.
    /// </summary>
    Secret,

    /// <summary>
    /// Yes or no, stored as <c>true</c> or <c>false</c>.
    /// </summary>
    Switch,

    /// <summary>
    /// A number, with a point before its decimals.
    /// </summary>
    Number,

    /// <summary>
    /// One of the setting's <see cref="EditableSetting.Choices"/>.
    /// </summary>
    Choice
}
