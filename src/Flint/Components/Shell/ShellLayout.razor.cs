using Flint.Components.Shell.Commands;
using Flint.Components.Shell.Navigation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Flint.Components.Shell;

/// <summary>
/// The frame of every page: the sidebar, the top bar, and the content, where an error boundary keeps a failing page
/// from taking the shell along.
/// </summary>
public partial class ShellLayout
{
    public const string BrowserModulePath = "./js/browser.js";

    private ErrorBoundary? _boundary;

    private ElementReference _main;

    private CommandCenter? _commands;

    private IJSObjectReference? _browser;

    // Null until the browser told it, and then every relative time of the page reads in it
    private TimeZoneInfo? _timeZone;

    private bool _collapsed;

    // The phone's navigation sheet, closed by every navigation
    private bool _navigationOpen;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IJSRuntime Js { get; set; } = null!;

    private string CurrentPath => new Uri(Navigation.Uri).AbsolutePath;

    private NavEntry? Current => NavEntries.All.SingleOrDefault(entry => entry.IsActiveAt(CurrentPath));

    // A navigation sets Body anew, so the next page starts without the last one's error or the sheet it came from
    protected override void OnParametersSet()
    {
        Recover();
        _navigationOpen = false;
    }

    // The zone is read once per circuit; one this server doesn't know leaves times in the server's
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        try
        {
            _browser = await Js.InvokeAsync<IJSObjectReference>("import", BrowserModulePath);
            var name = await _browser.InvokeAsync<string?>("timeZone");
            if (!TimeZoneInfo.TryFindSystemTimeZoneById(name ?? "", out var zone)) return;

            _timeZone = zone;
            StateHasChanged();
        }
        catch (JSDisconnectedException)
        {
            // The page left with its circuit, so no time is left to show
        }
    }

    private void OpenCommands() => _commands?.OpenPalette();

    private void Recover() => _boundary?.Recover();

    private void OpenNavigation() => _navigationOpen = true;

    private async Task SkipToContentAsync() => await _main.FocusAsync();

    public async ValueTask DisposeAsync()
    {
        if (_browser is null) return;

        try
        {
            await _browser.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The module died with its page
        }
    }
}
