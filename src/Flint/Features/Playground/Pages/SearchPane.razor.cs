using Flint.Features.Playground.Drafts;
using Flint.Features.Playground.Results;
using Flint.Features.Playground.Runs;
using Flint.Features.Playground.Snippets;
using Flint.Features.Searching;
using Flint.Infrastructure.Callers;
using Microsoft.AspNetCore.Components;

namespace Flint.Features.Playground.Pages;

/// <summary>The tab that searches. Its draft and run are the page's, so they outlive a change of tab.</summary>
public sealed partial class SearchPane
{
    private const string Example = "postgres full text search";

    private static readonly IReadOnlyList<string> Ranges =
        ["", .. Enum.GetNames<TimeRangePreset>(), SearchDraft.CustomRange];

    // What these hold is wrong, but closed away nobody would see it
    private static readonly string[] MoreFields =
        ["country", "language", "includeDomains", "excludeDomains", "timeoutMs"];

    private IReadOnlyDictionary<string, string> _errors = PlaygroundErrors.None;

    private RunBar? _bar;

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

    private string Doing =>
        Draft.ReadPages
            ? "Searching and scraping the pages found"
            : "Searching";

    private string? ErrorOf(string field) => _errors.GetValueOrDefault(field);

    private async Task StartAsync()
    {
        if (await ReadAsync() is not { } request) return;

        await Run.StartAsync((_, token) => SearchAsync(request, token));
        _errors = PlaygroundErrors.Of(Run.Failure);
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

    private async Task<SearchRequest?> ReadAsync()
    {
        var request = Read();
        if (request is null && _errors.ContainsKey("query") && _bar is not null) await _bar.FocusFieldAsync();

        return request;
    }

    // Null for a draft that is no request yet, whose fields then say why
    private SearchRequest? Read()
    {
        var problems = new DraftProblems();
        var request = Draft.Read(problems);
        _errors = problems.ByField;
        StateHasChanged();

        return _errors.Count > 0
            ? null
            : request;
    }

    private async Task UseExampleAsync()
    {
        await SetAsync(() => Draft.Query = Example);
        if (_bar is not null) await _bar.FocusFieldAsync();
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
}
