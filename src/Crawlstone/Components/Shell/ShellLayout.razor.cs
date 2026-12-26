using Crawlstone.Common.Browser;
using Crawlstone.Common.Navigation;
using Crawlstone.Components.Shell.Commands;
using Crawlstone.Ui.Primitives.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Shell;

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

    // Null until the browser told it, and then every relative time of the page reads in it
    private TimeZoneInfo? _timeZone;

    private bool _collapsed;

    // The phone's navigation sheet, closed by every navigation
    private bool _navigationOpen;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IJSRuntime Js { get; set; } = null!;

    private BrowserModule Browser => field ??= new(Js);

    private string CurrentPath => new Uri(Navigation.Uri).AbsolutePath;

    private NavEntry? Current => NavEntries.All.SingleOrDefault(entry => entry.IsActiveAt(CurrentPath));

    // A navigation sets Body anew, so the next page starts without the last one's error or the sheet it came from
    protected override void OnParametersSet()
    {
        Recover();
        _navigationOpen = false;
    }

    // Focus is kept from the start; the zone is read once, and an unknown one leaves times in the server's
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        await Browser.KeepFocusAsync(_main);
        var (_, name) = await Browser.InvokeAsync<string?>("timeZone");
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(name ?? "", out var zone)) return;

        _timeZone = zone;
        StateHasChanged();
    }

    private void OpenCommands() => _commands?.OpenPalette();

    private void Recover() => _boundary?.Recover();

    private void OpenNavigation() => _navigationOpen = true;

    private async Task SkipToContentAsync() => await _main.FocusIfRenderedAsync();

    public ValueTask DisposeAsync() => Browser.DisposeAsync();
}
