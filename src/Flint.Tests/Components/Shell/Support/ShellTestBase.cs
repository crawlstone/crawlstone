using Flint.Components.Shell;
using Flint.Components.Shell.Theming;
using Flint.Components.Ui;
using Flint.Infrastructure.Authorization;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Components.Shell.Support;

// The shell with a signed-in user and the theme its page loaded with
public abstract class ShellTestBase : ComponentTestBase
{
    protected const string UserName = "Anna Gruber";

    private string _path = "";

    protected override void InitializeComponentServices()
    {
        Services.AddUi();
        AddAuthorization()
            .SetAuthorized(UserName)
            .SetPolicies(Policies.Dashboard);

        // Resolves a service, so it comes after every registration
        Services.GetRequiredService<NavigationManager>().NavigateTo(_path);
    }

    protected IRenderedComponent<ShellLayout> RenderShellAt(string path) =>
        RenderShellAt(path, Text(Data.Overlays.Paragraph));

    protected IRenderedComponent<ShellLayout> RenderShellAt(string path, RenderFragment body)
    {
        _path = path;

        return Render<ShellLayout>(layout => layout
            .Add(shell => shell.Body, body)
            .AddCascadingValue(Theme.System));
    }
}
