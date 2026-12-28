namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// A configuration section the dashboard edits, whose settings are saved and hold together.
/// </summary>
/// <param name="Key">The configuration key of the section, such as <c>Llm</c>.</param>
/// <param name="Title">The title of its form.</param>
/// <param name="Settings">The settings the dashboard edits.</param>
public sealed record EditableSection(string Key, string Title, IReadOnlyList<EditableSetting> Settings)
{
    /// <summary>
    /// What the settings are for, in one sentence under the title.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// What to know before a change, shown above the form, <c>null</c> for nothing.
    /// </summary>
    public string? Note { get; init; }

    /// <summary>
    /// The switch that keeps the stored values out of the configuration, <c>null</c> when they count.
    /// </summary>
    public string? IgnoredBy { get; init; }

    /// <summary>
    /// The configuration key of a setting of this section, under which it is stored too.
    /// </summary>
    public string PathOf(EditableSetting setting) => $"{Key}:{setting.Name}";
}
