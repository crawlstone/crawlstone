using Flint.Components.Shell.Theming;
using Microsoft.AspNetCore.Components;

namespace Flint.Components;

/// <summary>The host page, with the theme of the browser's cookie on <c>html</c> for the first paint.</summary>
public partial class App
{
    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = null!;

    private Theme Theme => ThemeCookie.Read(HttpContext.Request);
}
