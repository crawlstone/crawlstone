using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Ui.Primitives.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace Crawlstone.Features.Settings.Pages;

/// <summary>The settings the database holds over the configuration, up to date with other tabs.</summary>
public sealed partial class SettingsPage : IAsyncDisposable
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(500);

    private readonly CancellationTokenSource _left = new();

    private LiveRefresh? _live;

    private IReadOnlyList<SectionState>? _states;

    private Caller? _by;

    private bool _failed;

    private ElementReference _content;

    [Inject]
    private ISettingsEditor Editor { get; set; } = null!;

    [Inject]
    private IEnumerable<ISettingsTest> Tests { get; set; } = null!;

    [Inject]
    private IEnumerable<ISecretRotation> Rotations { get; set; } = null!;

    [Inject]
    private ILiveFeed Feed { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState> Authentication { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        _live = new LiveRefresh(
            Feed, Time, RefreshInterval, _ => InvokeAsync(RefreshAsync), LiveTopics.Settings);
        _by = (await Authentication).User.Caller;

        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var states = new List<SectionState>();
            foreach (var section in Editor.Sections)
            {
                states.Add(await Editor.ReadAsync(section, _left.Token));
            }

            _states = states;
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

    private ISettingsTest? TestOf(SectionState state) =>
        Tests.FirstOrDefault(test => test.Section == state.Section.Name);

    private ISecretRotation? RotationOf(SectionState state) =>
        Rotations.FirstOrDefault(rotation => rotation.Section == state.Section.Name);

    public async ValueTask DisposeAsync()
    {
        _live?.Dispose();
        await _left.CancelAsync();
        _left.Dispose();
    }
}
