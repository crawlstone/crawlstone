using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Crawlstone.Components.Ui.Overlays;

namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

// A page that searches elsewhere as one types and hands the palette what the search found, whenever it answers
public sealed class CommandSearchPage : ComponentBase
{
    private string _query = "";

    private IReadOnlyList<CommandEntry> _found = [];

    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    // Held by the test, which releases the results in Act
    [Parameter, EditorRequired]
    public Func<string, Task<IReadOnlyList<CommandEntry>>> Search { get; set; } = _ => Task.FromResult(NoCommands);

    private static IReadOnlyList<CommandEntry> NoCommands => [];

    private EventCallback<string> Searching => EventCallback.Factory.Create<string>(this, SearchAsync);

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<CommandPalette>(0);
        builder.AddComponentParameter(1, nameof(CommandPalette.Title), Title);
        builder.AddComponentParameter(2, nameof(CommandPalette.Open), true);
        builder.AddComponentParameter(3, nameof(CommandPalette.Items), _found);
        builder.AddComponentParameter(4, nameof(CommandPalette.Query), _query);
        builder.AddComponentParameter(5, nameof(CommandPalette.QueryChanged), Searching);
        builder.AddComponentParameter(6, nameof(CommandPalette.Filter), (Func<CommandItem, string, bool>)KeepsEvery);
        builder.CloseComponent();
    }

    private async Task SearchAsync(string query)
    {
        _query = query;
        _found = await Search(query);
    }

    // What the search found already answers the query
    private static bool KeepsEvery(CommandItem command, string query) => true;
}
