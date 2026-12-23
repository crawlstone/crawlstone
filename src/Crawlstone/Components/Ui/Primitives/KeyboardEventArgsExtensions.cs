using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Components.Ui.Primitives;

internal static class KeyboardEventArgsExtensions
{
    extension(KeyboardEventArgs args)
    {
        /// <summary>
        /// Whether Alt, Ctrl or Meta is held, which makes the key a browser or system shortcut a widget leaves alone,
        /// as keyboard.js leaves its default; Shift is part of the key typed.
        /// </summary>
        public bool IsShortcut => args.AltKey || args.CtrlKey || args.MetaKey;

        /// <summary>
        /// The key as keyboard.js names it: "ArrowDown" alone, "Alt+ArrowDown" with Alt held, the modifiers Control,
        /// Alt and Meta in that order.
        /// </summary>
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
