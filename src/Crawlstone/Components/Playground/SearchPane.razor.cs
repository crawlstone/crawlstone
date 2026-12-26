using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Playground.Browser;
using Crawlstone.Playground.Drafts;
using Crawlstone.Playground.Formats;
using Crawlstone.Playground.Results;
using Crawlstone.Playground.Runs;
using Crawlstone.Playground.Snippets;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Playground;

/// <summary>The tab that searches. Its draft and run are the page's, so they outlive a change of tab.</summary>
public sealed partial class SearchPane : IAsyncDisposable
{
    private const string Example = "postgres full text search";

    private static readonly IReadOnlyList<string> Ranges =
        ["", .. Enum.GetNames<TimeRangePreset>(), SearchDraft.CustomRange];

    // What these hold is wrong, but closed away nobody would see it
    private static readonly string[] MoreFields =
        ["country", "language", "includeDomains", "excludeDomains", "timeoutMs"];

    private IReadOnlyDictionary<string, string> _errors = PlaygroundErrors.None;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private PlaygroundRunner Runner { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Parameter, EditorRequired]
    public SearchDraft Draft { get; set; } = null!;

    [Parameter, EditorRequired]
    public PlaygroundRun<AnsweredSearch> Run { get; set; } = null!;

    [Parameter, EditorRequired]
    public Caller Caller { get; set; } = null!;

    /// <summary>Raised after every change of the draft.</summary>
    [Parameter]
    public EventCallback OnChanged { get; set; }

    /// <summary>Raised with the address of a hit somebody wants to scrape.</summary>
    [Parameter]
    public EventCallback<string> OnScrape { get; set; }

    private PageFocus Focus => field ??= new(JS);

    private string Doing =>
        Draft.ReadPages
            ? "Searching and scraping the pages found"
            : "Searching";

    private string? ErrorOf(string field) => _errors.GetValueOrDefault(field);

    private async Task StartAsync()
    {
        if (Read() is not { } request) return;

        await Run.StartAsync((_, token) => SearchAsync(request, token));
        ShowErrors(PlaygroundErrors.Of(Run.Failure));
    }

    // The button that was pressed goes with the failure
    private Task RetryAsync()
    {
        Focus.Request(PageFocus.StartButton);
        return StartAsync();
    }

    // Wrong options may be far down or closed away, so the focus goes to the first
    private void ShowErrors(IReadOnlyDictionary<string, string> errors)
    {
        _errors = errors;
        if (errors.Count > 0) Focus.Request(PageFocus.FirstWrongField);
    }

    private async Task<AnsweredSearch> SearchAsync(SearchRequest request, CancellationToken cancellationToken)
    {
        var result = await Runner.SearchAsync(request, Caller, cancellationToken);

        return new AnsweredSearch(result, request.Sources);
    }

    private RequestSnippet? CreateSnippet() =>
        Read() is { } request
            ? RequestSnippet.Of(request, new Uri(Navigation.BaseUri))
            : null;

    // Null for a draft that is no request yet, whose fields then say why
    private SearchRequest? Read()
    {
        var problems = new DraftProblems();
        var request = Draft.Read(problems);
        ShowErrors(problems.ByField);
        StateHasChanged();

        return _errors.Count > 0
            ? null
            : request;
    }

    private async Task UseExampleAsync()
    {
        await SetAsync(() => Draft.Query = Example);
        Focus.Request(PageFocus.MainField);
    }

    private Task SetAsync(Action set)
    {
        set();
        return ChangedAsync();
    }

    // What was wrong may be right now; the next run finds out
    private Task ChangedAsync()
    {
        _errors = PlaygroundErrors.None;
        return OnChanged.InvokeAsync();
    }

    protected override Task OnAfterRenderAsync(bool firstRender) => Focus.ApplyAsync();

    public ValueTask DisposeAsync() => Focus.DisposeAsync();
}
