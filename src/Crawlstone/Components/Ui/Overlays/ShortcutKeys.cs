namespace Crawlstone.Components.Ui.Overlays;

// The key caps of a shortcut as menu items and commands take it: "Ctrl+D" is Ctrl and D
internal static class ShortcutKeys
{
    public static string[] Of(string? shortcut) =>
        shortcut?.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
}
