using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Flint.Components.Ui.Primitives;

namespace Flint.Components.Ui.Overlays;

/// <summary>
/// A menu of actions beside its trigger, with Radix's keyboard map: Enter, Space or ArrowDown on the trigger open it on
/// the first item and ArrowUp on the last; the arrows move with wrap, Home and End jump, a letter moves to the next
/// item it starts, disabled items are skipped; Enter or Space selects and closes, Escape and Tab close. It shows its
/// <see cref="Items"/> in the order of the list, which the keys follow.
/// </summary>
public partial class DropdownMenu() : PopoverBase("dropdown-menu")
{
    // The keys the trigger opens the menu with; Enter and Space keep their default, which presses the trigger
    private static readonly string[] TriggerKeys = ["ArrowDown", "ArrowUp"];

    // The keys the menu moves and acts with; Tab keeps its default, so focus moves on as the menu closes
    private static readonly string[] MenuKeys = ["ArrowDown", "ArrowUp", "Home", "End", "Enter", " ", "Escape"];

    // Each item's element by its place in the list, which the keys and the pointer move focus to
    private readonly Dictionary<int, ElementReference> _elements = [];

    // Keys typed on the trigger after the arrow that opens the menu, which move in it once it shows
    private readonly Queue<KeyboardEventArgs> _keysWhileOpening = [];

    private ElementReference _root;

    // The place of the item with the roving tab stop, which has focus while the menu does
    private int? _active;

    // A key on the trigger picks the item focus goes to once the menu shows; a click or code focuses the menu
    private DropdownMenuFocus _openingFocus = DropdownMenuFocus.Menu;

    // From an arrow on the trigger that opens the menu until it shows, which takes a JS call on a loaded machine
    private bool _opening;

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
        if (_active is { } active && !IsEnabled(active)) _active = null;
        if (!Open) EndOpening();
    }

    // The keys first, so the trigger holds back the menu's keys before the menu is shown
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await TriggerPreventedKeys.SetAsync(_root, KeysOnTrigger);
        await MenuPreventedKeys.SetAsync(Popup, MenuKeys);
        await Pointer.WatchAsync(Popup);
        await base.OnAfterRenderAsync(firstRender);
    }

    protected override async Task OnPopupToggledAsync(bool open)
    {
        var focus = _openingFocus;
        _openingFocus = DropdownMenuFocus.Menu;
        _opening = false;
        if (open)
        {
            await FocusOnOpenAsync(focus);
            await MoveByKeysWhileOpeningAsync();
            return;
        }

        EndOpening();
        _active = null;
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
        _active == index
            ? "0"
            : "-1";

    // Closes first, so focus is back on the trigger before the item's action opens a dialog or moves focus itself
    private async Task SelectAsync(int index)
    {
        if (!IsEnabled(index)) return;

        await ClosePopupAsync();
        await ((IDropdownMenuAction)Items[index]).OnSelect.InvokeAsync();
    }

    // Told of a move, not an enter, so a menu opening under a resting pointer keeps the keyboard's item; mouse only
    private async Task HighlightAsync(int index, string pointerType)
    {
        if (pointerType != "mouse" || _active == index || !IsEnabled(index)) return;

        await FocusItemAsync(index);
    }

    // An item the pointer left gives focus back to the menu, so no item stays highlighted behind the pointer
    private async Task UnhighlightAsync(int index)
    {
        if (_active != index) return;

        _active = null;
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
    private Task OnMenuKeyDownAsync(KeyboardEventArgs args) =>
        args.KeyChord switch
        {
            "ArrowDown" => FocusItemAsync(FirstOf(ItemsAroundActive())),
            "ArrowUp" => FocusItemAsync(LastOf(ItemsAroundActive())),
            "Home" => FocusItemAsync(FirstOf(EnabledItems)),
            "End" => FocusItemAsync(LastOf(EnabledItems)),
            "Enter" or " " => SelectActiveAsync(),
            "Escape" or "Tab" => ClosePopupAsync(),
            _ => FocusItemAsync(ItemStartingWith(args.KeyChord))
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

        _active = item;
        StateHasChanged();
        await _elements[item].FocusAsync(preventScroll: true);
    }

    // Anchor positioning keeps the menu beside its trigger in view, so moving focus into it never scrolls the page
    private Task FocusMenuAsync() => Popup.FocusAsync(preventScroll: true).AsTask();

    private Task SelectActiveAsync() =>
        _active is { } active
            ? SelectAsync(active)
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
        var from = _active ?? -1;
        var after = Enumerable.Range(from + 1, Items.Count - from - 1);
        var before = Enumerable.Range(0, Math.Max(from, 0));

        return after
            .Concat(before)
            .Where(IsEnabled);
    }

    // An item or a radio item; labels and separators take no focus
    private bool IsEnabled(int index) =>
        index < Items.Count && Items[index] is IDropdownMenuAction { Disabled: false };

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
        await base.DisposeAsync();
        await TriggerPreventedKeys.DisposeAsync();
        await MenuPreventedKeys.DisposeAsync();
        await Pointer.DisposeAsync();
    }
}
