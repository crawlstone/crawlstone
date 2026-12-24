using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Overlays.Commands;
using Crawlstone.Ui.Overlays.Menus;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Gallery;

public partial class GalleryOnce
{
    private static readonly TimeSpan Work = TimeSpan.FromMilliseconds(200);

    private readonly SortedDictionary<string, int> _runs = [];

    private bool _paletteOpen;

    private bool _asked;

    private string? _name = "Outreach";

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    private IReadOnlyList<DropdownMenuEntry> Menu =>
    [
        new DropdownMenuItem("Test", IconName.RefreshCw, OnSelect: Callback("test")),
        new DropdownMenuItem("Disable", IconName.Pause, OnSelect: Callback("disable")),
        new DropdownMenuItem("Forget", IconName.Trash, OnSelect: Callback("forget"))
    ];

    private IReadOnlyList<CommandEntry> Commands =>
    [
        new CommandItem("Clear the cache", IconName.Trash, OnSelect: Callback("clear")),
        new CommandItem("Test every proxy", IconName.RefreshCw, OnSelect: Callback("test-all"))
    ];

    private string Told =>
        _runs.Count == 0
            ? "Nothing ran yet"
            : $"Ran: {string.Join(", ", _runs.Select(run => $"{run.Key} {run.Value} times"))}";

    private EventCallback Callback(string action) => EventCallback.Factory.Create(this, () => RunAsync(action));

    private async Task RunAsync(string action)
    {
        await Task.Delay(Work, Time);
        Count(action);
    }

    private void Remove()
    {
        _asked = false;
        Count("removal");
    }

    private void Count(string action) => _runs[action] = _runs.GetValueOrDefault(action) + 1;
}
