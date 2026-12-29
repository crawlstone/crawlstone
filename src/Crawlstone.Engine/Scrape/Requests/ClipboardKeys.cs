namespace Crawlstone.Engine.Scrape.Requests;

// No key may copy or paste
internal static class ClipboardKeys
{
    // `Numpad0` types an Insert
    private static readonly HashSet<string> Inserts = Names("Insert", "Numpad0");

    // Paste and copy
    private static readonly HashSet<string> Letters = Names("V", "KeyV", "C", "KeyC");

    // Shift alone makes a capital letter of one, and Alt a page's own shortcut
    private static readonly HashSet<string> Commands =
        Names("Control", "ControlLeft", "ControlRight", "ControlOrMeta", "Meta", "MetaLeft", "MetaRight");

    // As the browser names them, such as `Control+V`; a key in the middle is pressed as well
    public static bool AreIn(string shortcut)
    {
        var keys = shortcut.Split('+');

        return (keys.Length > 1 && keys.Any(Inserts.Contains))
            || (keys.Any(Letters.Contains) && keys.Any(Commands.Contains));
    }

    private static HashSet<string> Names(params string[] names) => new(names, StringComparer.OrdinalIgnoreCase);
}
