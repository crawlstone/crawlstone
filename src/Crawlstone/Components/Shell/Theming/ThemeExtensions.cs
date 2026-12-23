using Crawlstone.Components.Ui.Primitives;

namespace Crawlstone.Components.Shell.Theming;

public static class ThemeExtensions
{
    extension(Theme theme)
    {
        // The value of data-theme, which fixes the tokens' scheme; without one it follows the system
        public string? DataTheme =>
            theme is Theme.System
                ? null
                : theme.DataValue;

        public Theme Next() =>
            theme switch
            {
                Theme.System => Theme.Light,
                Theme.Light => Theme.Dark,
                _ => Theme.System
            };
    }
}
