using Flint.Components.Shell.Theming;
using Microsoft.AspNetCore.Components;

namespace Flint.Components;

/// <summary>The interactive root: the router, and the theme the page loaded with for the theme button.</summary>
public partial class Routes
{
    [Parameter, EditorRequired]
    public Theme Theme { get; set; }
}
