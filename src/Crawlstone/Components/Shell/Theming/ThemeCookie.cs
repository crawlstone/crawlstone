namespace Crawlstone.Components.Shell.Theming;

// The browser's theme, which js/theme.js writes and the host page renders before any script runs
public static class ThemeCookie
{
    public const string Name = "crawlstone-theme";

    public static Theme Read(HttpRequest request) =>
        request.Cookies[Name] switch
        {
            "light" => Theme.Light,
            "dark" => Theme.Dark,
            _ => Theme.System
        };
}
