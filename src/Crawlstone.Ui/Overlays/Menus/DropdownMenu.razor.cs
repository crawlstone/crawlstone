using Crawlstone.Ui.Overlays.Popovers;
using Crawlstone.Ui.Primitives;
using Crawlstone.Ui.Primitives.Focus;
using Crawlstone.Ui.Primitives.Keyboard;
using Crawlstone.Ui.Primitives.Pointer;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Ui.Overlays.Menus;

/// <summary>
/// A menu of actions beside its trigger, with Radix's keyboard map: Enter, Space or ArrowDown on the trigger open it on
/// the first item and ArrowUp on the last; the arrows move with wrap, Home and End jump, a letter moves to the next
/// item it starts, disabled items are skipped; Enter or Space selects and closes, Escape and Tab close. It shows its
/// <see cref="Items"/> in the order of the list, which the keys follow. Until the browser closed it, a second click
/// selects nothing, and an item whose action still runs only closes a menu opened again.
/// </summary>
public partial class DropdownMenu : PopoverBase
{
    // The keys the trigger opens the menu with; Enter and Space keep their default, which presses the trigger
    private static readonly string[] TriggerKeys = ["ArrowDown", "ArrowUp"];

    // The keys the menu moves and acts with; Tab keeps its default, so focus moves on as the menu closes
    private static readonly string[] MenuKeys = ["ArrowDown", "ArrowUp", "Home", "End", "Enter", " ", "Escape"];

    // Each item's element by the item itself, so it stays right when items before it leave or arrive
    private readonly Dictionary<(string Text, int Before), ElementReference> _elements = [];

    // Keys typed on the trigger after the arrow that opens the menu, which move in it once it shows
    private readonly Queue<KeyboardEventArgs> _keysWhileOpening = [];

    private readonly ActionGate _gate;

    private ElementReference _root;

    // The item with the roving tab stop, which has focus while the menu does
    private Occurrence<string?>? _active;

    // The place focus was last put on, which shows another item once the list changes
    private int? _focused;

    // A key on the trigger picks the item focus goes to once the menu shows; a click or code focuses the menu
    private DropdownMenuFocus _openingFocus = DropdownMenuFocus.Menu;

    // From an arrow on the trigger that opens the menu until it shows, which takes a JS call on a loaded machine
    private bool _opening;

    // From a selection until the browser closed the menu, so what was clicked in it meanwhile has arrived
    private bool _selected;

    // Set once it left the page, where a click sent before that starts nothing
    private bool _disposed;

    public DropdownMenu() : base("dropdown-menu") => _gate = new ActionGate(StateHasChanged);

    /// <summary>The menu's items, radio items, labels and separators, in the order it shows them.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<DropdownMenuEntry> Items { get; set; } = [];

    protected override string PopupRole => "menu";

    // The root holds the trigger, whose keys bubble to it
    private PreventedKeys TriggerPreventedKeys => field ??= new(JS);

    private PreventedKeys MenuPreventedKeys => field ??= new(JS);

    private PointerHighlight Pointer => field ??= new(JS, new PointerTarget
    {
        Over = (item, pointerType) => InvokeAsync(() => HighlightAsync(item, pointerType)),
        Left = item => InvokeAsync(() => UnhighlightAsync(item))
    });

    // Items are known by their text, since a page builds new records on every render; labels and separators have none
    private IReadOnlyList<string?> Texts => [.. Items.Select(entry => (entry as IDropdownMenuAction)?.Text)];

    // Where the active item stands now, -1 for none
    private int ActiveIndex => _active?.IndexIn(Texts) ?? -1;

    // Also the render key of the item's element, which keeps one element per item
    private (string Text, int Before) KeyOf(int index)
    {
        var occurrence = Occurrence<string?>.Of(Texts, index)!.Value;
        return (occurrence.Item!, occurrence.Before);
    }

    private IEnumerable<int> EnabledItems =>
        Enumerable
            .Range(0, Items.Count)
            .Where(IsEnabled);

    // While an arrow opens the menu, the trigger holds back the menu's keys too: they neither press it nor scroll
    private string[] KeysOnTrigger =>
        _opening
            ? MenuKeys
            : TriggerKeys;

    // A list that changed under the tab stop leaves no item active; a closed Open means the page refused an open
    protected override void OnParametersSet()
    {
        if (!IsEnabled(ActiveIndex)) _active = null;
        if (!Open) EndOpening();
    }

    // The keys first, so the trigger holds back the menu's keys before the menu is shown
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        _gate.RenderShown();
        await TriggerPreventedKeys.SetAsync(_root, KeysOnTrigger);
        await MenuPreventedKeys.SetAsync(Popup, MenuKeys);
        await Pointer.WatchAsync(Popup);
        await OpenOnArrowsAsync(_root);
        await base.OnAfterRenderAsync(firstRender);
        await KeepFocusOnActiveAsync();
    }

    protected override async Task OnPopupToggledAsync(bool open)
    {
        var focus = _openingFocus;
        _openingFocus = DropdownMenuFocus.Menu;
        _opening = false;
        if (open)
        {
            // A key in the menu may have come before the news that it opened, and has moved the focus already
            if (_active is null) await FocusOnOpenAsync(focus);
            await MoveByKeysWhileOpeningAsync();
            return;
        }

        EndOpening();
        _active = null;
        _focused = null;
        StateHasChanged();
    }

    // In the order they were typed, as if the menu had shown at once; a key that closes the menu drops the rest
    private async Task MoveByKeysWhileOpeningAsync()
    {
        while (_keysWhileOpening.TryDequeue(out var key))
        {
            await OnMenuKeyDownAsync(key);
        }
    }

    // A menu that closed, or whose open the page refused, leaves the keys typed for it unused
    private void EndOpening()
    {
        _opening = false;
        _keysWhileOpening.Clear();
    }

    private string TabIndexOf(int index) =>
        ActiveIndex == index
            ? "0"
            : "-1";

    // Closes first, so focus is back on the trigger before the item's action opens a dialog or moves focus itself
    private async Task SelectAsync(IDropdownMenuAction action, (string Text, int Before) key)
    {
        if (action.Disabled || _selected || _disposed) return;

        await CloseSelectedAsync();
        await _gate.RunAsync(key, () => action.OnSelect.InvokeAsync());
    }

    private async Task CloseSelectedAsync()
    {
        _selected = true;
        try
        {
            await ClosePopupAsync();
        }
        finally
        {
            _selected = false;
        }
    }

    // Told of a move, not an enter, so a menu opening under a resting pointer keeps the keyboard's item; mouse only
    private async Task HighlightAsync(int index, string pointerType)
    {
        if (pointerType != "mouse" || ActiveIndex == index || !IsEnabled(index)) return;

        await FocusItemAsync(index);
    }

    // An item the pointer left gives focus back to the menu, so no item stays highlighted behind the pointer
    private async Task UnhighlightAsync(int index)
    {
        if (ActiveIndex != index) return;

        _active = null;
        _focused = null;
        StateHasChanged();
        await FocusMenuAsync();
    }

    // A closed menu opens on Enter and Space through popovertarget, so those keys only pick the item it opens on
    private async Task OnTriggerKeyDownAsync(KeyboardEventArgs args)
    {
        if (args.IsShortcut) return;

        if (_opening)
        {
            await OnKeyWhileOpeningAsync(args);
            return;
        }

        switch (args.Key)
        {
            case "Enter" or " ":
                _openingFocus = DropdownMenuFocus.First;
                break;
            case "ArrowDown":
                await OpenOnAsync(DropdownMenuFocus.First);
                break;
            case "ArrowUp":
                await OpenOnAsync(DropdownMenuFocus.Last);
                break;
        }
    }

    // Tab moves focus on and closes the menu at once (APG); other keys wait for it to show, their default held back
    private Task OnKeyWhileOpeningAsync(KeyboardEventArgs args)
    {
        if (args.Key == "Tab") return ClosePopupAsync();

        _keysWhileOpening.Enqueue(args);
        return Task.CompletedTask;
    }

    // Tab closes the menu here and keeps its default, which moves focus on (APG menu button)
    private async Task OnMenuKeyDownAsync(KeyboardEventArgs args)
    {
        if (_opening)
        {
            await OnKeyWhileOpeningAsync(args);
            return;
        }

        await StartOnOpeningFocusAsync();
        await MoveByKeyAsync(args.KeyChord);
    }

    // The browser shows the menu a round trip before the news of it arrives, and the key moves on from where it opens
    private async Task StartOnOpeningFocusAsync()
    {
        if (_openingFocus == DropdownMenuFocus.Menu) return;

        var focus = _openingFocus;
        _openingFocus = DropdownMenuFocus.Menu;
        await FocusOnOpenAsync(focus);
    }

    private Task MoveByKeyAsync(string key) =>
        key switch
        {
            "ArrowDown" => FocusItemAsync(FirstOf(ItemsAroundActive())),
            "ArrowUp" => FocusItemAsync(LastOf(ItemsAroundActive())),
            "Home" => FocusItemAsync(FirstOf(EnabledItems)),
            "End" => FocusItemAsync(LastOf(EnabledItems)),
            "Enter" or " " => SelectActiveAsync(),
            "Escape" or "Tab" => ClosePopupAsync(),
            _ => FocusItemAsync(ItemStartingWith(key))
        };

    // An open menu takes the key as a move into it; a closed one opens and moves once it shows
    private async Task OpenOnAsync(DropdownMenuFocus focus)
    {
        if (Open)
        {
            await FocusOnOpenAsync(focus);
            return;
        }

        _openingFocus = focus;
        _opening = true;
        await OpenPopupAsync();
    }

    private Task FocusOnOpenAsync(DropdownMenuFocus focus) =>
        focus switch
        {
            DropdownMenuFocus.First => FocusItemAsync(FirstOf(EnabledItems)),
            DropdownMenuFocus.Last => FocusItemAsync(LastOf(EnabledItems)),
            _ => FocusMenuAsync()
        };

    // The items render while the menu is closed too, so the element is there; the render moves the tab stop to it
    private async Task FocusItemAsync(int? index)
    {
        if (index is not { } item) return;

        _active = Occurrence<string?>.Of(Texts, item);
        _focused = item;
        StateHasChanged();

        // An item that arrived since the last render has no element yet
        if (!_elements.TryGetValue(KeyOf(item), out var element)) return;

        await element.FocusIfRenderedAsync(preventScroll: true);
    }

    // The list changed under the focus: it follows the active item, or goes back to the menu when that one left
    private Task KeepFocusOnActiveAsync()
    {
        var active = ActiveIndex;
        if (_focused is not { } focused || focused == active) return Task.CompletedTask;
        if (active >= 0) return FocusItemAsync(active);

        _focused = null;
        return FocusMenuAsync();
    }

    // Anchor positioning keeps the menu beside its trigger in view, so moving focus into it never scrolls the page
    private Task FocusMenuAsync() => Popup.FocusIfRenderedAsync(preventScroll: true).AsTask();

    private Task SelectActiveAsync() =>
        ActiveIndex is var active and >= 0 && Items[active] is IDropdownMenuAction action
            ? SelectAsync(action, KeyOf(active))
            : Task.CompletedTask;

    // Typeahead by the first letter: the next enabled item after the active one whose text starts with the key
    private int? ItemStartingWith(string key)
    {
        if (key.Length != 1) return null;

        var around = ItemsAroundActive();
        var starting = around.Where(index => StartsWith(index, key));
        return FirstOf(starting);
    }

    private bool StartsWith(int index, string key) =>
        ((IDropdownMenuAction)Items[index]).Text.StartsWith(key, StringComparison.CurrentCultureIgnoreCase);

    // The enabled items after the active one, then those before it, so a step or a search wraps around the ends
    private IEnumerable<int> ItemsAroundActive()
    {
        var from = ActiveIndex;
        var after = Enumerable.Range(from + 1, Items.Count - from - 1);
        var before = Enumerable.Range(0, Math.Max(from, 0));

        return after
            .Concat(before)
            .Where(IsEnabled);
    }

    // An item or a radio item; labels and separators take no focus
    private bool IsEnabled(int index) =>
        index >= 0 && index < Items.Count && Items[index] is IDropdownMenuAction { Disabled: false };

    private static int? FirstOf(IEnumerable<int> indexes) =>
        indexes
            .Cast<int?>()
            .FirstOrDefault();

    private static int? LastOf(IEnumerable<int> indexes) =>
        indexes
            .Cast<int?>()
            .LastOrDefault();

    public override async ValueTask DisposeAsync()
    {
        _disposed = true;
        await base.DisposeAsync();
        await TriggerPreventedKeys.DisposeAsync();
        await MenuPreventedKeys.DisposeAsync();
        await Pointer.DisposeAsync();
    }
}
