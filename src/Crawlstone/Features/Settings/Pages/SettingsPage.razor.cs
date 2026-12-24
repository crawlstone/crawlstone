using Crawlstone.Components.Shell.Navigation;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Forms.Selects;
using Crawlstone.Ui.Primitives.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Settings.Pages;

/// <summary>The runtime settings by section, searchable over all of them, up to date with other tabs.</summary>
public sealed partial class SettingsPage : IAsyncDisposable
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(500);

    private readonly CancellationTokenSource _left = new();

    private LiveRefresh? _live;

    private IReadOnlyList<SettingState>? _states;

    // The paths of the rows that hold something typed and not saved
    private readonly HashSet<string> _unsaved = [];

    private Caller? _by;

    private bool _failed;

    private ElementReference _content;

    private FilterAddress _address = null!;

    [Inject]
    private ISettingsEditor Editor { get; set; } = null!;

    [Inject]
    private ILiveFeed Feed { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState> Authentication { get; set; } = null!;

    // Null where the page is rendered without the router, as alone in a test
    [CascadingParameter]
    private HeadingFocus? Heading { get; set; }

    [Parameter]
    public string? Section { get; set; }

    [SupplyParameterFromQuery(Name = "q")]
    private string? Search { get; set; }

    private bool Searching => !string.IsNullOrWhiteSpace(Search);

    private SettingsSection? Current =>
        Section is null
            ? Editor.Sections.FirstOrDefault()
            : Editor.Sections.FirstOrDefault(section =>
                section.Name.Equals(Section, StringComparison.OrdinalIgnoreCase));

    // The section of the address, or every section's settings that match the search
    private IReadOnlyList<(SettingsSection Section, SettingState[] States)> Shown =>
    [
        .. Editor.Sections
            .Where(section => Searching || section == Current)
            .Select(section => (section, StatesOf(section)))
            .Where(shown => shown.Item2.Length > 0)
    ];

    protected override async Task OnInitializedAsync()
    {
        _address = new FilterAddress(Navigation, JS, Time);
        _live = new LiveRefresh(
            Feed, Time, RefreshInterval, _ => InvokeAsync(RefreshAsync), LiveTopics.Settings);
        _by = (await Authentication).User.Caller;

        await LoadAsync();
    }

    // A row that isn't shown any more has lost what was typed in it
    protected override void OnParametersSet()
    {
        if (_states is null) return;

        var shown = Shown
            .SelectMany(section => section.States)
            .Select(state => state.Definition.Path);

        _unsaved.IntersectWith(shown);
    }

    // The trail names a section only when the address does; a search shows several and keeps its own
    protected override async Task OnParametersSetAsync()
    {
        // Not while an address is on its way, which the step would undo
        if (Section is not null || Searching || _address.Latest != Navigation.Uri || Current is not { } first) return;

        Heading?.StaysFor(LinkOf(first));
        await _address.GoToAsync(LinkOf(first), replaces: true);
    }

    private async Task LoadAsync()
    {
        try
        {
            _states = await Editor.ListAsync(_left.Token);
            _failed = false;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // What is on screen stays, drafts included; only a page without anything says it failed
            _failed = _states is null;
        }
    }

    // The button goes away with the answer, so the focus moves to what holds the content before that
    private async Task RetryAsync()
    {
        await _content.FocusIfRenderedAsync();
        await LoadAsync();
    }

    private async Task RefreshAsync()
    {
        await LoadAsync();
        StateHasChanged();
    }

    private SettingState[] StatesOf(SettingsSection section) =>
    [
        .. _states!
            .Where(state => section.Settings.Contains(state.Definition))
            .Where(state => !Searching || Matches(section, state.Definition))
    ];

    // Versions count over all settings, so every change in the section raises it
    private int VersionOf(SettingsSection section) =>
        _states!
            .Where(state => section.Settings.Contains(state.Definition))
            .Max(state => state.Version);

    private bool HasUnsaved(SettingsSection section) =>
        section.Settings.Any(setting => _unsaved.Contains(setting.Path));

    private void NoteUnsaved(string path, bool isUnsaved)
    {
        if (isUnsaved) _unsaved.Add(path);
        else _unsaved.Remove(path);
    }

    private bool Matches(SettingsSection section, SettingDefinition setting)
    {
        var sought = Search!.Trim();
        string[] texts = [section.Title, setting.Label, setting.Help];

        return texts.Any(text => text.Contains(sought, StringComparison.CurrentCultureIgnoreCase));
    }

    private Task<bool> SearchAsync(string? search) => _address.SetAsync("q", search);

    private static string LinkOf(SettingsSection section) => $"/settings/{section.Name.ToLowerInvariant()}";

    public async ValueTask DisposeAsync()
    {
        _live?.Dispose();
        await _left.CancelAsync();
        _left.Dispose();
        if (_address is not null) await _address.DisposeAsync();
    }
}
