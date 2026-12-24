using Crawlstone.Ui.Primitives.Focus;
using Crawlstone.Ui.Primitives.Keyboard;
using Crawlstone.Ui.Primitives.PartLists;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Navigation.TabLists;

/// <summary>
/// Tabs that switch between panels. Arrow keys move to the next enabled tab and select it, Home and End to the first
/// and last, as in Radix's automatic activation.
/// </summary>
public partial class Tabs : IAsyncDisposable
{
    private TabItem? _focusPending;

    private ElementReference _tablist;

    /// <summary>
    /// The <see cref="TabItem"/>s, which the tab list shows in the order of the markup, an <c>@if</c> or
    /// <c>@foreach</c> around one included. A tab inside another component throws, since its place is unknown
    ///.
    /// </summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The selected tab's <see cref="TabItem.Value"/>; by default the first enabled tab.</summary>
    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public EventCallback<string> ValueChanged { get; set; }

    [Parameter]
    public TabsOrientation Orientation { get; set; } = TabsOrientation.Horizontal;

    [Parameter]
    public TabsVariant Variant { get; set; } = TabsVariant.Default;

    /// <summary>What the tabs switch between, for screen readers ("Campaign details").</summary>
    [Parameter]
    public string? Label { get; set; }

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    private bool IsVertical => Orientation == TabsOrientation.Vertical;

    // A disabled tab is never selected; the first enabled one stands in for it, as it does when no value is set
    private TabItem? Selected => Enabled.FirstOrDefault(item => item.Value == Value) ?? Enabled.FirstOrDefault();

    private IEnumerable<TabItem> Enabled => Items.All.Where(item => !item.Disabled);

    private string NextKey =>
        IsVertical
            ? "ArrowDown"
            : "ArrowRight";

    private string PreviousKey =>
        IsVertical
            ? "ArrowUp"
            : "ArrowLeft";

    private DeclaredParts<TabItem> Items => field ??= new(nameof(Tabs), ThrowIfValuesRepeat);

    // The keys the list moves with keep the page from scrolling under it
    private PreventedKeys PreventedKeys => field ??= new(JS);

    // A panel is keyed by its tab's value, so two tabs of one value would leave Blazor two siblings of one key
    internal void Declare(TabItem item) => Items.Declare(item);

    private static void ThrowIfValuesRepeat(IReadOnlyList<TabItem> items)
    {
        var repeated = items
            .CountBy(item => item.Value)
            .Where(value => value.Value > 1)
            .Select(value => value.Key)
            .FirstOrDefault();

        if (repeated is not null)
        {
            throw new InvalidOperationException($"Two TabItems of these Tabs share the Value '{repeated}'.");
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await PreventedKeys.SetAsync(_tablist, [PreviousKey, NextKey, "Home", "End"]);
        await FocusPendingAsync();
    }

    private async Task FocusPendingAsync()
    {
        if (_focusPending is not { } item) return;

        _focusPending = null;
        await item.TabElement.FocusIfRenderedAsync();
    }

    private async Task HandleKeyDownAsync(KeyboardEventArgs args)
    {
        if (args.IsShortcut) return;

        var target = TargetOf(args.Key);
        if (target is null || target == Selected) return;

        _focusPending = target;
        await SelectAsync(target);
    }

    private async Task SelectAsync(TabItem item)
    {
        if (item == Selected) return;

        Value = item.Value;
        await ValueChanged.InvokeAsync(item.Value);
    }

    // Keys reach the list from its focused tab, which is the selected one, so an enabled tab always exists here
    private TabItem? TargetOf(string key)
    {
        var enabled = Enabled.ToList();
        var index = enabled.IndexOf(Selected!);

        return key switch
        {
            "Home" => enabled[0],
            "End" => enabled[^1],
            _ when key == NextKey => enabled[(index + 1) % enabled.Count],
            _ when key == PreviousKey => enabled[(index - 1 + enabled.Count) % enabled.Count],
            _ => null
        };
    }

    public ValueTask DisposeAsync() => PreventedKeys.DisposeAsync();
}
