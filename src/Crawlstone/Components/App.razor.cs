using Crawlstone.Components.Shell.Theming;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Components;

/// <summary>The host page, with the theme of the browser's cookie on <c>html</c> for the first paint.</summary>
public partial class App
{
    // Prerendering would ask for every page's data twice, and show it, the skeleton and it again
    private static readonly IComponentRenderMode Interactive = new InteractiveServerRenderMode(prerender: false);

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = null!;

    private Theme Theme => ThemeCookie.Read(HttpContext.Request);
}
