namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// A configuration section the dashboard edits, whose settings are saved and hold together.
/// </summary>
/// <param name="Key">The configuration key of the section, such as <c>Crawlstone:Llm</c>.</param>
/// <param name="Title">The title of its form.</param>
/// <param name="Settings">The settings the dashboard edits.</param>
public sealed record EditableSection(string Key, string Title, IReadOnlyList<EditableSetting> Settings)
{
    private const string Root = "Crawlstone:";

    /// <summary>
    /// What the paths of its stored values start with, such as <c>Llm</c>.
    /// </summary>
    public string Name => Key[Root.Length..];

    /// <summary>
    /// What to know before a change, shown above the form, <c>null</c> for nothing.
    /// </summary>
    public string? Note { get; init; }

    /// <summary>
    /// The switch that keeps the stored values out of the configuration, <c>null</c> when they count.
    /// </summary>
    public string? IgnoredBy { get; init; }

    /// <summary>
    /// The path under which a setting of this section is stored.
    /// </summary>
    public string PathOf(EditableSetting setting) => $"{Name}:{setting.Name}";

    /// <summary>
    /// The configuration key of a stored path.
    /// </summary>
    public static string KeyOf(string path) => Root + path;
}
