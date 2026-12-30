using Microsoft.AspNetCore.Http;

namespace Crawlstone.Dashboard.Common.Themes;

/// <summary>
/// The browser's theme as a cookie.
/// </summary>
// js/theme.js writes it, and the host page renders it before any script runs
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
