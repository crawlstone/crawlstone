using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Playground.Browser;
using Crawlstone.Playground.Drafts;
using Crawlstone.Playground.Formats;
using Crawlstone.Playground.Runs;
using Crawlstone.Playground.Snippets;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Playground;

/// <summary>The tab that scrapes one page. Its draft and run are the page's, so they outlive a change of tab.</summary>
public sealed partial class ScrapePane : IAsyncDisposable
{
    private const string Example = "https://example.com";

    private IReadOnlyDictionary<string, string> _errors = PlaygroundErrors.None;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private PlaygroundRunner Runner { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Parameter, EditorRequired]
    public ScrapeDraft Draft { get; set; } = null!;

    [Parameter, EditorRequired]
    public PlaygroundRun<ScrapeResult> Run { get; set; } = null!;

    [Parameter, EditorRequired]
    public Caller Caller { get; set; } = null!;

    /// <summary>Raised after every change of the draft.</summary>
    [Parameter]
    public EventCallback OnChanged { get; set; }

    private PageFocus Focus => field ??= new(JS);

    private string? AfterCancel =>
        Draft.Actions.Count > 0
            ? "What the actions had done on the site by then stays."
            : null;

    private string? RetryNote =>
        Draft.Actions.Count > 0
            ? "Trying again runs the actions once more, so a form may be sent twice."
            : null;

    private async Task StartAsync()
    {
        if (Read() is not { } request) return;

        await Run.StartAsync((onStep, token) => Runner.ScrapeAsync(request, Caller, onStep, token));
        ShowErrors(PlaygroundErrors.Of(Run.Failure, Draft));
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

    private RequestSnippet? CreateSnippet() =>
        Read() is { } request
            ? RequestSnippet.Of(request, new Uri(Navigation.BaseUri))
            : null;

    // Null for a draft that is no request yet, whose fields then say why
    private ScrapeRequest? Read()
    {
        var problems = new DraftProblems();
        var request = Draft.Read(problems);
        ShowErrors(problems.ByField);
        StateHasChanged();

        return _errors.Count > 0
            ? null
            : request;
    }

    private Task SetUrlAsync(string url)
    {
        Draft.Url = url;
        return ChangedAsync();
    }

    private async Task UseExampleAsync()
    {
        await SetUrlAsync(Example);
        Focus.Request(PageFocus.MainField);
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
