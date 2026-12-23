using Crawlstone.Components.Shell.Navigation;
using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Components.Ui.Overlays;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Shell.Commands;

/// <summary>
/// The command palette, the shortcut sheet and the keys that open them or jump to a page. The keys are read in the
/// browser, which calls in only for a match.
/// </summary>
public partial class CommandCenter
{
    public const string ModulePath = "./js/shortcuts.js";

    private DotNetObjectReference<CommandCenter>? _self;

    private bool _paletteOpen;

    private bool _shortcutsOpen;

    private bool _singleKeys = true;

    [Inject]
    private IJSRuntime Js { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    private CommandKeysModule Keys => field ??= new(Js);

    private IReadOnlyList<CommandEntry> Commands =>
    [
        new CommandGroup("Go to", [.. NavEntries.All.Select(PageCommand)]),
        new CommandGroup("Actions",
        [
            Command("Issue API key", IconName.KeyRound, "/api-keys?action=issue"),
            Command("New scrape", IconName.Terminal, "/playground"),
            new CommandItem("Show keyboard shortcuts", IconName.Command, OnSelect: Callback(OpenShortcuts))
        ])
    ];

    public void OpenPalette()
    {
        _paletteOpen = true;
        StateHasChanged();
    }

    [JSInvokable]
    public Task TogglePaletteAsync() =>
        InvokeAsync(() =>
        {
            _paletteOpen = !_paletteOpen;
            StateHasChanged();
        });

    [JSInvokable]
    public Task OpenShortcutsAsync() =>
        InvokeAsync(() =>
        {
            OpenShortcuts();
            StateHasChanged();
        });

    [JSInvokable]
    public Task GoToAsync(string letter) =>
        InvokeAsync(() =>
        {
            var entry = NavEntries.All.SingleOrDefault(entry => letter == entry.Shortcut.ToString());
            if (entry is not null) Navigation.NavigateTo(entry.Href);
        });

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        _self = DotNetObjectReference.Create(this);
        var letters = NavEntries.All
            .Select(entry => entry.Shortcut.ToString())
            .ToArray();

        await Keys.StartAsync(_self, letters);
        var (ran, enabled) = await Keys.InvokeAsync<bool>("singleKeysEnabled");
        if (!ran) return;

        _singleKeys = enabled;
        StateHasChanged();
    }

    private void OpenShortcuts() => _shortcutsOpen = true;

    private async Task SetSingleKeysAsync(bool enabled)
    {
        _singleKeys = enabled;
        await Keys.InvokeVoidAsync("setSingleKeys", enabled);
    }

    private CommandItem PageCommand(NavEntry entry)
    {
        var shortcut = $"G+{char.ToUpperInvariant(entry.Shortcut)}";
        var open = Callback(() => Navigation.NavigateTo(entry.Href));

        return new CommandItem(entry.Title, entry.Icon, shortcut, OnSelect: open);
    }

    private CommandItem Command(string text, IconName icon, string href)
    {
        var open = Callback(() => Navigation.NavigateTo(href));

        return new CommandItem(text, icon, OnSelect: open);
    }

    private EventCallback Callback(Action action) => EventCallback.Factory.Create(this, action);

    public async ValueTask DisposeAsync()
    {
        await Keys.DisposeAsync();
        _self?.Dispose();
    }
}
