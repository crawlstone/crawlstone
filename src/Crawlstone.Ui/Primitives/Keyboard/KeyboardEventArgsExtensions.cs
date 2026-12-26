using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Ui.Primitives.Keyboard;

internal static class KeyboardEventArgsExtensions
{
    extension(KeyboardEventArgs args)
    {
        // Alt, Ctrl or Meta make a browser or system shortcut a widget leaves alone; Shift is part of the typed key
        public bool IsShortcut => args.AltKey || args.CtrlKey || args.MetaKey;

        // The key as keyboard.js names it: "ArrowDown", or "Alt+ArrowDown", modifiers in the order Control, Alt, Meta
        public string KeyChord =>
            Modifier(args.CtrlKey, "Control")
            + Modifier(args.AltKey, "Alt")
            + Modifier(args.MetaKey, "Meta")
            + args.Key;
    }

    private static string Modifier(bool held, string name) =>
        held
            ? name + "+"
            : "";
}
