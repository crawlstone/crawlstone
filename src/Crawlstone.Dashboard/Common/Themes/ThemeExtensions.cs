using Crawlstone.Ui.Primitives;

namespace Crawlstone.Dashboard.Common.Themes;

public static class ThemeExtensions
{
    extension(Theme theme)
    {
        /// <summary>
        /// The value of <c>data-theme</c>, <c>null</c> to follow the system.
        /// </summary>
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
