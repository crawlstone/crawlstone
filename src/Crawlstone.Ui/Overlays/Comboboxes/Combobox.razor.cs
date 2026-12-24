using Crawlstone.Ui.Primitives;
using Crawlstone.Ui.Primitives.Focus;
using Crawlstone.Ui.Primitives.Keyboard;
using Crawlstone.Ui.Primitives.Pointer;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Overlays.Comboboxes;

/// <summary>
/// A text field that suggests items as one types, the APG editable combobox with list autocomplete: typing, ArrowDown
/// or the chevron open the list, the arrows move through it with wrap, Enter chooses, Escape closes it and a second
/// Escape clears the field. Focus stays in the field, which points at the active option. Inside a FormField it takes
/// the field's id, label, description and state. Further attributes land on the input, the class on its wrapper.
/// </summary>
public partial class Combobox<TItem> : IAsyncDisposable
{
    // The arrows move through the list, Alt+ArrowDown opens it and Alt+ArrowUp closes it, open or closed
    private static readonly string[] ClosedKeys = ["ArrowDown", "ArrowUp", "Alt+ArrowDown", "Alt+ArrowUp"];

    // Open, the field also takes Enter and Escape; Tab, Home and End keep their default
    private static readonly string[] OpenKeys = [.. ClosedKeys, "Enter", "Escape"];

    // Closed, Enter keeps submitting a form, and Escape on an empty field still closes a dialog around it
    private static readonly string[] ClosedKeysWithText = [.. ClosedKeys, "Escape"];

    private readonly string _listId = ElementIds.Next("combobox-list");

    private ElementReference _input;

    private ElementReference _popup;

    private ElementReference _list;

    // What the browser shows, which follows Open once the render landed
    private bool _shown;

    private IReadOnlyList<TItem> _matches = [];

    private Occurrence<TItem>? _active;

    private ListNavigation _navigation;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Parameter, EditorRequired]
    public IReadOnlyList<TItem> Items { get; set; } = [];

    /// <summary>The text an item shows and is found by; its <c>ToString()</c> by default.</summary>
    [Parameter]
    public Func<TItem, string> ItemText { get; set; } = item => item?.ToString() ?? "";

    /// <summary>Whether an item matches the typed text; by default its text contains it, ignoring case.</summary>
    [Parameter]
    public Func<TItem, string, bool>? Filter { get; set; }

    /// <summary>An example of what to type, never a replacement for a label.</summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>The name of the field and its list outside a FormField; inside one its label names both.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>Whether the list shows: typing, arrows and the chevron open it, Escape and leaving shut it.</summary>
    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>Raised once the browser shows the list, whether typing, a key, the chevron or code opened it.</summary>
    [Parameter]
    public EventCallback OnOpened { get; set; }

    /// <summary>
    /// The text typed since an item was last chosen, which filters the list; null while the field shows the chosen
    /// item. Bound, it lets a page search elsewhere as one types.
    /// </summary>
    [Parameter]
    public string? InputValue { get; set; }

    [Parameter]
    public EventCallback<string?> InputValueChanged { get; set; }

    private string Text => InputValue ?? ChosenText;

    private string ChosenText =>
        Value is null
            ? ""
            : ItemText(Value);

    private string State =>
        Open
            ? "open"
            : "closed";

    private string Expanded =>
        Open
            ? "true"
            : "false";

    // Where the active match stands now, -1 for none
    private int ActiveIndex => _active?.IndexIn(_matches) ?? -1;

    private string? ActiveId =>
        Open && ActiveIndex is var active and >= 0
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

    private IReadOnlyList<string> HandledKeys =>
        (Open, Text.Length > 0) switch
        {
            (true, _) => OpenKeys,
            (false, true) => ClosedKeysWithText,
            _ => ClosedKeys
        };

    private PreventedKeys PreventedKeys => field ??= new(JS);

    private OverlayModule Overlay => field ??= new(JS);

    private PointerHighlight Pointer => field ??= new(JS, new PointerTarget
    {
        Over = (option, _) => InvokeAsync(() => Highlight(option)),
        Wheeled = () => InvokeAsync(UsePointer)
    });

    // Items or text that change while the list is open keep it open on what still matches
    protected override void OnParametersSet()
    {
        _matches = FindMatches();
        if (!Open) _active = null;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await PreventedKeys.SetAsync(_input, HandledKeys);
        await Pointer.WatchAsync(_list);
        await ShowOrHideListAsync();
    }

    private async Task ShowOrHideListAsync()
    {
        if (Open == _shown) return;

        _shown = Open;
        if (Open)
        {
            await Overlay.ShowPopoverAsync(_popup);
            await OnOpened.InvokeAsync();
            return;
        }

        await Overlay.HidePopoverAsync(_popup);
    }

    // Typing opens the list on what matches, with no option active yet, as the APG example does
    private async Task OnInputAsync(string text)
    {
        await ChangeInputValueAsync(text);
        await ChangeOpenAsync(true);
    }

    // Alt+ArrowDown opens the list with no option active and Alt+ArrowUp closes it (APG); other shortcuts pass
    private async Task OnKeyDownAsync(KeyboardEventArgs args)
    {
        switch (args.KeyChord)
        {
            case "Alt+ArrowDown":
                await ChangeOpenAsync(true);
                break;
            case "Alt+ArrowUp":
                await ChangeOpenAsync(false);
                break;
            case "ArrowDown":
                await MoveAsync(1);
                break;
            case "ArrowUp":
                await MoveAsync(-1);
                break;
            case "Enter" when Open:
                await ChooseActiveAsync();
                break;
            case "Escape" when Open:
                await ChangeOpenAsync(false);
                break;
            case "Escape":
                await ClearAsync();
                break;
        }
    }

    // Focus left the field: the list closes and the field shows the chosen item again, as nothing new was chosen
    private async Task OnFocusOutAsync()
    {
        await ChangeInputValueAsync(null);
        await ChangeOpenAsync(false);
    }

    // The chevron opens the list for a pointer and leaves focus in the field, where the keys and typing go on
    private async Task ToggleAsync()
    {
        await ChangeOpenAsync(!Open);
        await _input.FocusIfRenderedAsync(preventScroll: true);
    }

    // A closed list opens on its first option for ArrowDown and its last for ArrowUp; an open one moves with wrap
    private async Task MoveAsync(int step)
    {
        await ChangeOpenAsync(true);
        _navigation = ListNavigation.Keyboard;

        var next = ListStep.Next(ActiveIndex, step, _matches.Count);
        _active = Occurrence<TItem>.Of(_matches, next);
    }

    private Task ChooseActiveAsync() =>
        ActiveIndex is var active and >= 0
            ? ChooseAsync(_matches[active])
            : ChangeOpenAsync(false);

    private async Task ChooseAsync(TItem item)
    {
        await ChangeInputValueAsync(null);
        await ChangeOpenAsync(false);
        await ChangeValueAsync(item);

        NotifyValueCommitted();
    }

    // The second Escape empties the field, and with it the value
    private async Task ClearAsync()
    {
        if (Text.Length == 0) return;

        await ChangeInputValueAsync(null);
        await ChangeValueAsync(default!);

        NotifyValueCommitted();
    }

    private async Task ChangeOpenAsync(bool open)
    {
        if (!open) _active = null;
        if (open == Open) return;

        Open = open;
        await OpenChanged.InvokeAsync(open);
    }

    private async Task ChangeInputValueAsync(string? text)
    {
        if (text == InputValue) return;

        InputValue = text;
        _matches = FindMatches();
        _active = null;

        await InputValueChanged.InvokeAsync(text);
    }

    // The matches may have shrunk since the browser saw the option
    private void Highlight(int index)
    {
        if (index >= _matches.Count) return;

        _active = Occurrence<TItem>.Of(_matches, index);
        _navigation = ListNavigation.Pointer;
        StateHasChanged();
    }

    private void UsePointer()
    {
        _navigation = ListNavigation.Pointer;
        StateHasChanged();
    }

    private List<TItem> FindMatches()
    {
        var query = InputValue ?? "";
        return [.. Items.Where(item => query.Length == 0 || IsMatch(item, query))];
    }

    private bool IsMatch(TItem item, string query) =>
        Filter?.Invoke(item, query) ?? ItemText(item).Contains(query, StringComparison.CurrentCultureIgnoreCase);

    private bool IsChosen(TItem item) => Value is not null && EqualityComparer<TItem>.Default.Equals(item, Value);

    private string OptionId(int index) => $"{_listId}-option-{index}";

    public async ValueTask DisposeAsync()
    {
        await PreventedKeys.DisposeAsync();
        await Pointer.DisposeAsync();
        await Overlay.DisposeAsync();
    }
}
