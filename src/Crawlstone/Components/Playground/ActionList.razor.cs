using Crawlstone.Engine.Features;
using Crawlstone.Playground.Drafts;
using Crawlstone.Playground.Formats;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Overlays.Menus;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Playground;

/// <summary>The actions of a scrape: added, filled in, moved and removed.</summary>
public sealed partial class ActionList
{
    private readonly Dictionary<ActionDraft, ActionRow> _rows = [];

    private Button? _add;

    private string _told = "";

    // Moving an element takes the focus off it, so it is given back once the move is on the page
    private Func<ValueTask>? _focus;

    [Parameter, EditorRequired]
    public List<ActionDraft> Actions { get; set; } = null!;

    [Parameter, EditorRequired]
    public IReadOnlyDictionary<string, string> Errors { get; set; } = null!;

    [Parameter]
    public EventCallback OnChanged { get; set; }

    private string HeadingId { get; } = ElementIds.Next("actions");

    private IReadOnlyList<DropdownMenuEntry> Choices =>
    [
        .. Enum
            .GetValues<ActionKind>()
            .Select(kind => new DropdownMenuItem(
                PlaygroundWords.Of(kind),
                OnSelect: EventCallback.Factory.Create(this, () => AddAsync(kind))))
    ];

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focus is not { } focus) return;

        _focus = null;
        await focus();
    }

    private ActionRow RowOf(ActionDraft action)
    {
        if (_rows.TryGetValue(action, out var row)) return row;

        return _rows[action] = new ActionRow();
    }

    private Task AddAsync(ActionKind kind)
    {
        Actions.Add(new ActionDraft(kind));
        _told = $"{PlaygroundWords.Of(kind)} added as step {Actions.Count}";

        return OnChanged.InvokeAsync();
    }

    private Task MoveAsync(ActionDraft action, int step)
    {
        var from = Actions.IndexOf(action);
        var to = from + step;
        if (from < 0 || to < 0 || to >= Actions.Count) return Task.CompletedTask;

        Actions.RemoveAt(from);
        Actions.Insert(to, action);
        _told = $"{PlaygroundWords.Of(action.Kind)} is now step {to + 1} of {Actions.Count}";
        _focus = () => FocusMoved(action, step, to);

        return OnChanged.InvokeAsync();
    }

    // The same button again, or the other one where the list ends
    private ValueTask FocusMoved(ActionDraft action, int step, int position)
    {
        var row = RowOf(action);
        var goesUp = (step < 0 && position > 0) || position == Actions.Count - 1;
        var button = goesUp ? row.Up : row.Down;

        return button?.FocusAsync() ?? ValueTask.CompletedTask;
    }

    private Task RemoveAsync(ActionDraft action)
    {
        var position = Actions.IndexOf(action);
        if (position < 0) return Task.CompletedTask;

        Actions.RemoveAt(position);
        _rows.Remove(action);
        _told = $"{PlaygroundWords.Of(action.Kind)} removed";
        _focus = () => FocusAfterRemoval(position);

        return OnChanged.InvokeAsync();
    }

    private ValueTask FocusAfterRemoval(int position)
    {
        if (Actions.Count == 0) return _add?.FocusAsync() ?? ValueTask.CompletedTask;

        var next = Actions[Math.Min(position, Actions.Count - 1)];

        return RowOf(next).Remove?.FocusAsync() ?? ValueTask.CompletedTask;
    }
}
