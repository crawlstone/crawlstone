using Crawlstone.Components.Shell.Theming;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Documents;

public partial class Document
{
    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    /// <summary>What happened and what to do.</summary>
    [Parameter, EditorRequired]
    public string Text { get; set; } = "";

    [Parameter, EditorRequired]
    public RenderFragment? Action { get; set; }

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = null!;

    private Theme Theme => ThemeCookie.Read(HttpContext.Request);
}
