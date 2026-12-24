using Crawlstone.Ui.Overlays.Dialogs;
using Crawlstone.Ui.Primitives;
using Crawlstone.Ui.Primitives.Keyboard;
using Crawlstone.Ui.Primitives.Pointer;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Ui.Overlays.Commands;

/// <summary>
/// A modal search over commands, after Linear, Raycast and Vercel: a field on top and the commands that contain the
/// typed text below it, loose or in groups, in the order of <see cref="Items"/>. The arrows move the active command
/// with wrap, Enter runs it and closes the palette, Escape or a click outside closes it. Focus stays in the field,
/// which points at the active command. The title names the palette for screen readers only; opening it by a shortcut
/// is the app's. Until the browser closed it, a second press runs nothing, and a command whose action still runs only
/// closes a palette opened again.
/// </summary>
public partial class CommandPalette : ModalBase
{
    // Home and End keep moving the caret in the field, as in the APG combobox
    private static readonly string[] HandledKeys = ["ArrowDown", "ArrowUp", "Enter"];

    private readonly ActionGate _gate;

    private ElementReference _input;

    private ElementReference _list;

    // Every command in the order the palette shows it, a group's commands where the group stands
    private List<CommandItem> _commands = [];

    // The place of the command the arrows or the pointer moved to; until then the first one available is active
    private Occurrence<string>? _moved;

    private ListNavigation _navigation;

    // From a choice until the browser closed the palette, so what was pressed in it meanwhile has arrived
    private bool _chosen;

    // Set once it left the page, where a press sent before that runs nothing
    private bool _disposed;

    public CommandPalette() : base("command-palette") => _gate = new ActionGate(StateHasChanged);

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

    // Commands are known by their text: a page builds new records, with new callbacks, on every render
    private IReadOnlyList<string> Texts => [.. _commands.Select(command => command.Text)];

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

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        _commands = [.. Items.SelectMany(CommandsOf)];
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        _gate.RenderShown();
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
        var moved = _moved?.IndexIn(Texts) ?? -1;
        if (moved >= 0 && IsShown(moved)) return moved;

        // One of several commands of this text left: nothing is active, so Enter never runs its namesake
        if (_moved is { } choice && choice.IsInDoubtIn(Texts)) return null;

        return Places
            .Cast<int?>()
            .FirstOrDefault(IsAvailable);
    }

    private string? OptionIdOf(int? place) =>
        place is { } command
            ? OptionId(command)
            : null;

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
    private async Task RunAsync(CommandItem command, int index)
    {
        if (command.Disabled || _chosen || _disposed) return;

        var place = Occurrence<string>.Of(Texts, index);
        await CloseChosenAsync();
        await _gate.RunAsync(place ?? (object)command.Text, () => command.OnSelect.InvokeAsync());
    }

    private async Task CloseChosenAsync()
    {
        _chosen = true;
        try
        {
            await CloseDialogAsync();
        }
        finally
        {
            _chosen = false;
        }
    }

    // A mouse on an enabled command; touch runs a command without a highlight
    private void Highlight(int index, string pointerType)
    {
        if (pointerType != "mouse" || index >= _commands.Count || _commands[index].Disabled) return;

        _navigation = ListNavigation.Pointer;
        _moved = Occurrence<string>.Of(Texts, index);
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
                await RunAsync(_commands[active], active);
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
        if (to >= 0) _moved = Occurrence<string>.Of(Texts, available[to]);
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

    public override async ValueTask DisposeAsync()
    {
        _disposed = true;
        await base.DisposeAsync();
        await PreventedKeys.DisposeAsync();
        await Pointer.DisposeAsync();
    }
}
