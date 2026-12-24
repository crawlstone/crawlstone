using Crawlstone.Ui.Overlays;
using Crawlstone.Ui.Primitives;
using Crawlstone.Ui.Primitives.Focus;
using Crawlstone.Ui.Primitives.Keyboard;
using Crawlstone.Ui.Primitives.Pointer;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Forms.Selects;

/// <summary>
/// A choice of one item from a short list, the APG select-only combobox: Enter, Space, the arrows, Home, End, a click
/// or typed letters open the list, the arrows and letters move through it, Enter, Space or Tab choose and Escape
/// closes it with the value kept. Focus stays on the trigger, which points at the active option. Further attributes
/// land on the trigger, the class on its wrapper.
/// </summary>
public partial class Select<TValue> : IAsyncDisposable
{
    // The keys that open the closed list, which must not press the trigger or scroll the page
    private static readonly string[] ClosedKeys =
        ["ArrowDown", "ArrowUp", "Alt+ArrowDown", "Alt+ArrowUp", "Home", "End", "Enter", " "];

    // Open, Escape closes the list only, never a dialog around it; Tab keeps its default, so focus moves on
    private static readonly string[] OpenKeys = [.. ClosedKeys, "Escape"];

    private readonly string _listId = ElementIds.Next("select-list");

    private ElementReference _control;

    private ElementReference _popup;

    private ElementReference _list;

    private bool _open;

    // What the browser shows, which follows _open once the render landed
    private bool _shown;

    private Occurrence<TValue>? _active;

    private ListNavigation _navigation;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Parameter, EditorRequired]
    public IReadOnlyList<TValue> Items { get; set; } = [];

    /// <summary>The text an item shows and is found by; its <c>ToString()</c> by default.</summary>
    [Parameter]
    public Func<TValue, string> ItemText { get; set; } = item => item?.ToString() ?? "";

    /// <summary>A prompt ("Choose a district") shown while the value is none of the items, never a choice.</summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>The name of the control and its list outside a FormField; inside one its label names both.</summary>
    [Parameter]
    public string? Label { get; set; }

    private int SelectedIndex
    {
        get
        {
            for (var index = 0; index < Items.Count; index++)
            {
                if (EqualityComparer<TValue>.Default.Equals(Items[index], Value)) return index;
            }

            return -1;
        }
    }

    // Where the active item stands now, -1 for none
    private int ActiveIndex => _active?.IndexIn(Items) ?? -1;

    private bool ShowsPlaceholder => Placeholder is not null && SelectedIndex < 0;

    private string? ValueText =>
        SelectedIndex is var index and >= 0
            ? ItemText(Items[index])
            : Placeholder;

    private string State =>
        _open
            ? "open"
            : "closed";

    private string Expanded =>
        _open
            ? "true"
            : "false";

    private string? ActiveId =>
        _open && ActiveIndex is var active and >= 0
            ? OptionId(active)
            : null;

    private string? LabelledBy => Field?.LabelId;

    private string? AccessibleLabel =>
        Field is null
            ? Label
            : null;

    // The wrapper is the list's anchor; a dashed name per instance keeps anchors apart
    private string AnchorStyle => $"anchor-name: --{_listId}";

    private string PositionStyle => $"position-anchor: --{_listId}";

    private PreventedKeys PreventedKeys => field ??= new(JS);

    private OverlayModule Overlay => field ??= new(JS);

    private PointerHighlight Pointer => field ??= new(JS, new PointerTarget
    {
        Over = (option, _) => InvokeAsync(() => Highlight(option)),
        Wheeled = () => InvokeAsync(UsePointer)
    });

    private TypeAhead TypeAhead => field ??= new(Time);

    /// <summary>
    /// Moves focus to the select, as a page does whose focused control went away; before the select's first render
    /// it does nothing, so a page calls it once the render that shows the select is done.
    /// </summary>
    public ValueTask FocusAsync() => _control.FocusIfRenderedAsync();

    /// <summary>For a focus that a script moves.</summary>
    public ElementReference Element => _control;

    protected override void OnParametersSet()
    {
        if (IsDisabled) Close();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await PreventedKeys.SetAsync(_control, _open ? OpenKeys : ClosedKeys);
        await Pointer.WatchAsync(_list);
        await ShowOrHideListAsync();
    }

    private async Task ShowOrHideListAsync()
    {
        if (_open == _shown) return;

        _shown = _open;
        if (_open) await Overlay.ShowPopoverAsync(_popup);
        else await Overlay.HidePopoverAsync(_popup);
    }

    // Safari focuses no button on a click, and the list closes only when focus leaves the trigger
    private async Task ToggleAsync()
    {
        if (_open) Close();
        else Open(SelectedIndex);

        await _control.FocusIfRenderedAsync(preventScroll: true);
    }

    private async Task OnKeyDownAsync(KeyboardEventArgs args)
    {
        if (IsTypedLetter(args))
        {
            MoveByLetter(args.Key);
            return;
        }

        if (_open) await OnOpenKeyDownAsync(args.KeyChord);
        else OnClosedKeyDown(args.KeyChord);
    }

    // A space belongs to the letters while one types, as in "United States"
    private bool IsTypedLetter(KeyboardEventArgs args) =>
        !args.IsShortcut && args.Key.Length == 1 && (args.Key != " " || TypeAhead.IsTyping);

    private void OnClosedKeyDown(string key)
    {
        switch (key)
        {
            case "ArrowDown" or "Alt+ArrowDown" or "Enter" or " ":
                Open(SelectedIndex);
                break;
            case "ArrowUp" or "Home":
                Open(0);
                break;
            case "End":
                Open(Items.Count - 1);
                break;
        }
    }

    private async Task OnOpenKeyDownAsync(string key)
    {
        switch (key)
        {
            case "ArrowDown":
                MoveTo(ListStep.Next(ActiveIndex, 1, Items.Count));
                break;
            case "ArrowUp":
                MoveTo(ListStep.Next(ActiveIndex, -1, Items.Count));
                break;
            case "Home":
                MoveTo(0);
                break;
            case "End":
                MoveTo(Items.Count - 1);
                break;
            case "Enter" or " " or "Tab" or "Alt+ArrowUp":
                await ChooseActiveAsync();
                break;
            case "Escape":
                Close();
                break;
        }
    }

    private void MoveByLetter(string key)
    {
        if (!_open) Open(SelectedIndex);

        List<string> texts = [.. Items.Select(ItemText)];
        var found = TypeAhead.Find(key, texts, ActiveIndex);
        if (found >= 0) MoveTo(found);
    }

    // Opens on the chosen item, else the first
    private void Open(int active)
    {
        _open = true;
        MoveTo(Math.Max(active, 0));
    }

    private void Close()
    {
        _open = false;
        _active = null;
        TypeAhead.Clear();
    }

    private void MoveTo(int index)
    {
        _navigation = ListNavigation.Keyboard;
        _active = Occurrence<TValue>.Of(Items, index);
    }

    // An active item that left the list chooses nothing
    private async Task ChooseActiveAsync()
    {
        var active = ActiveIndex;
        if (active < 0) Close();
        else await ChooseAsync(Items[active]);
    }

    private async Task ChooseAsync(TValue item)
    {
        Close();
        await ChangeValueAsync(item);
        NotifyValueCommitted();
    }

    // The list may have shrunk since the browser saw the option
    private void Highlight(int index)
    {
        if (index >= Items.Count) return;

        _active = Occurrence<TValue>.Of(Items, index);
        _navigation = ListNavigation.Pointer;
        StateHasChanged();
    }

    private void UsePointer()
    {
        _navigation = ListNavigation.Pointer;
        StateHasChanged();
    }

    private string OptionId(int index) => $"{_listId}-option-{index}";

    public async ValueTask DisposeAsync()
    {
        await PreventedKeys.DisposeAsync();
        await Pointer.DisposeAsync();
        await Overlay.DisposeAsync();
    }
}
