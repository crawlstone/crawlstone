using Flint.Components.Shell.Navigation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Flint.Components.Shell;

/// <summary>
/// The frame of every page: the sidebar, the top bar, and the content, where an error boundary keeps a failing page
/// from taking the shell along.
/// </summary>
public partial class ShellLayout
{
    private ErrorBoundary? _boundary;

    private ElementReference _main;

    private bool _collapsed;

    // The phone's navigation sheet, closed by every navigation
    private bool _navigationOpen;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    private string CurrentPath => new Uri(Navigation.Uri).AbsolutePath;

    // A navigation sets Body anew, so the next page starts without the last one's error or the sheet it came from
    protected override void OnParametersSet()
    {
        Recover();
        _navigationOpen = false;
    }

    private void Recover() => _boundary?.Recover();

    private void OpenNavigation() => _navigationOpen = true;

    private async Task SkipToContentAsync() => await _main.FocusAsync();
}
