namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>A configuration section the dashboard edits, whose settings are saved and hold together.</summary>
public sealed record EditableSection(string Key, string Title, IReadOnlyList<EditableSetting> Settings)
{
    private const string Root = "Crawlstone:";

    // What the paths of its stored values start with, such as Llm
    public string Name => Key[Root.Length..];

    // What to know before a change, above its form
    public string? Note { get; init; }

    /// <summary>The switch that keeps the stored values out of the configuration, or null when they count.</summary>
    public string? IgnoredBy { get; init; }

    public string PathOf(EditableSetting setting) => $"{Name}:{setting.Name}";

    public static string KeyOf(string path) => Root + path;
}
