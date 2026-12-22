using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Flint.Components.Ui.Primitives;

namespace Flint.Components.Ui.Overlays;

/// <summary>
/// A modal search over commands, after Linear, Raycast and Vercel: a field on top and the commands that contain the
/// typed text below it, loose or in groups, in the order of <see cref="Items"/>. The arrows move the active command
/// with wrap, Enter runs it and closes the palette, Escape or a click outside closes it. Focus stays in the field,
/// which points at the active command. The title names the palette for screen readers only; opening it by a shortcut
/// is the app's.
/// </summary>
public partial class CommandPalette() : ModalBase("command-palette")
{
    // Home and End keep moving the caret in the field, as in the APG combobox
    private static readonly string[] HandledKeys = ["ArrowDown", "ArrowUp", "Enter"];

    private ElementReference _input;

    private ElementReference _list;

    // Every command in the order the palette shows it, a group's commands where the group stands
    private List<CommandItem> _commands = [];

    // The place of the command the arrows or the pointer moved to; until then the first one available is active
    private int? _moved;

    private ListNavigation _navigation;

    /// <summary>The commands and groups of commands, in the order the palette shows them.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<CommandEntry> Items { get; set; } = [];

    /// <summary>
    /// The typed text, which filters <see cref="Items"/>. Bound, it lets a page search elsewhere as one types and pass
    /// the results as new items, even ones that arrive later; the palette points at the first that matches.
    /// </summary>
    [Parameter]
    public string Query { get; set; } = "";

    [Parameter]
    public EventCallback<string> QueryChanged { get; set; }

    /// <summary>
    /// Whether a command matches the typed text; by default its text contains it, ignoring case. A page whose items
    /// already answer the query passes one that keeps every command.
    /// </summary>
    [Parameter]
    public Func<CommandItem, string, bool>? Filter { get; set; }

    /// <summary>The prompt in the empty field; "Search or run" by default.</summary>
    [Parameter]
    public string? Placeholder { get; set; }

    private string ListId => $"{DialogId}-list";

    private string PlaceholderText => Placeholder ?? "Search or run";

    private IEnumerable<int> Places => Enumerable.Range(0, _commands.Count);

    private bool HasMatches => Places.Any(IsShown);

    // Each entry with its position among the items and the place of its first command
    private IEnumerable<(CommandEntry Entry, int Position, int First)> Entries
    {
        get
        {
            var first = 0;
            for (var position = 0; position < Items.Count; position++)
            {
                var entry = Items[position];
                yield return (entry, position, first);
                first += CountOf(entry);
            }
        }
    }

    // Only typed text can find nothing; an empty palette before any is no search that failed
    private bool ShowsNoResults => Query.Length > 0 && !HasMatches;

    private PreventedKeys PreventedKeys => field ??= new(JS);

    private PointerHighlight Pointer => field ??= new(JS, new PointerTarget
    {
        Over = (option, pointerType) => InvokeAsync(() => Highlight(option, pointerType)),
        Wheeled = () => InvokeAsync(UsePointer)
    });

    // New records every render: the moved command stays active as the nth command of its text
    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        var moved = MovedCommand();
        _commands = [.. Items.SelectMany(CommandsOf)];

        _moved = PlaceOf(moved);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!IsRendered) return;

        await PreventedKeys.SetAsync(_input, HandledKeys);
        await Pointer.WatchAsync(_list);
    }

    // Typing filters the commands and makes the first one that matches active, as cmdk does
    private async Task ChangeQueryAsync(string query)
    {
        _moved = null;
        if (query == Query) return;

        Query = query;
        await QueryChanged.InvokeAsync(query);
    }

    // The command the arrows or the pointer moved to while it is shown, else the first one available
    private int? ResolveActive()
    {
        if (_moved is { } moved && IsShown(moved)) return moved;

        return Places
            .Cast<int?>()
            .FirstOrDefault(IsAvailable);
    }

    private string? OptionIdOf(int? place) =>
        place is { } command
            ? OptionId(command)
            : null;

    private CommandOccurrence? MovedCommand()
    {
        if (_moved is not { } moved || moved >= _commands.Count) return null;

        var text = _commands[moved].Text;
        var before = _commands
            .Take(moved)
            .Count(command => command.Text == text);

        return new CommandOccurrence(text, before);
    }

    private int? PlaceOf(CommandOccurrence? occurrence)
    {
        if (occurrence is not { } command) return null;

        var places = Places
            .Where(place => _commands[place].Text == command.Text)
            .Skip(command.Before)
            .Cast<int?>();

        return places.FirstOrDefault();
    }

    private bool IsShown(int index) => Query.Length == 0 || Matches(_commands[index], Query);

    private bool Matches(CommandItem command, string query) =>
        Filter?.Invoke(command, query) ?? command.Text.Contains(query, StringComparison.CurrentCultureIgnoreCase);

    private bool IsAvailable(int? index) => index is { } place && !_commands[place].Disabled && IsShown(place);

    private bool HasShown(int first, int count) =>
        Enumerable
            .Range(first, count)
            .Any(IsShown);

    private string OptionId(int index) => $"{ListId}-option-{index}";

    private string HeadingId(int position) => $"{ListId}-group-{position}";

    // Closes first, so focus is back on the opener before the command opens a dialog or moves focus itself
    private async Task RunAsync(int index)
    {
        if (_commands[index].Disabled) return;

        await CloseDialogAsync();
        await _commands[index].OnSelect.InvokeAsync();
    }

    // A mouse on an enabled command; touch runs a command without a highlight
    private void Highlight(int index, string pointerType)
    {
        if (pointerType != "mouse" || index >= _commands.Count || _commands[index].Disabled) return;

        _navigation = ListNavigation.Pointer;
        _moved = index;
        StateHasChanged();
    }

    private async Task OnKeyDownAsync(KeyboardEventArgs args)
    {
        if (args.IsShortcut) return;

        switch (args.Key)
        {
            case "ArrowDown":
                Move(1);
                break;
            case "ArrowUp":
                Move(-1);
                break;
            case "Enter" when ResolveActive() is { } active:
                await RunAsync(active);
                break;
        }
    }

    // Escape, a click outside, a command run or a false Open closed it: the next opening starts empty
    private async Task OnCloseAsync()
    {
        _navigation = ListNavigation.Pointer;
        await ChangeQueryAsync("");
        await OnClosedAsync();
    }

    // The arrows pass over disabled commands and wrap at both ends
    private void Move(int step)
    {
        var available = Places
            .Where(place => IsAvailable(place))
            .ToList();

        var from = ResolveActive() is { } active
            ? available.IndexOf(active)
            : -1;

        var to = ListStep.Next(from, step, available.Count);
        _navigation = ListNavigation.Keyboard;
        if (to >= 0) _moved = available[to];
    }

    private void UsePointer()
    {
        _navigation = ListNavigation.Pointer;
        StateHasChanged();
    }

    // An option may carry aria-checked, so a choice of a set says which one is in effect; a plain command says nothing
    private static string? CheckedOf(CommandItem command) =>
        command.Checked switch
        {
            true => "true",
            false => "false",
            null => null
        };

    private static int CountOf(CommandEntry entry) => CommandsOf(entry).Count;

    private static IReadOnlyList<CommandItem> CommandsOf(CommandEntry entry) =>
        entry switch
        {
            CommandGroup group => group.Items,
            CommandItem item => [item],
            _ => throw new UnknownEntryException(nameof(CommandPalette), entry.GetType())
        };

    // A command by its text and the number of commands of that text before it
    private readonly record struct CommandOccurrence(string Text, int Before);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await PreventedKeys.DisposeAsync();
        await Pointer.DisposeAsync();
    }
}
