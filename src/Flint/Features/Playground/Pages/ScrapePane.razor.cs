using Flint.Features.Playground.Drafts;
using Flint.Features.Playground.Runs;
using Flint.Features.Playground.Snippets;
using Flint.Features.Scraping;
using Flint.Infrastructure.Callers;
using Microsoft.AspNetCore.Components;

namespace Flint.Features.Playground.Pages;

/// <summary>The tab that scrapes one page. Its draft and run are the page's, so they outlive a change of tab.</summary>
public sealed partial class ScrapePane
{
    private const string Example = "https://example.com";

    private IReadOnlyDictionary<string, string> _errors = PlaygroundErrors.None;

    private RunBar? _bar;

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

    private string? AfterCancel =>
        Draft.Actions.Count > 0
            ? "What the actions had done on the site by then stays."
            : null;

    private async Task StartAsync()
    {
        if (await ReadAsync() is not { } request) return;

        await Run.StartAsync((onRung, token) => Runner.ScrapeAsync(request, Caller, onRung, token));
        _errors = PlaygroundErrors.Of(Run.Failure);
    }

    private RequestSnippet? CreateSnippet() =>
        Read() is { } request
            ? RequestSnippet.Of(request, new Uri(Navigation.BaseUri))
            : null;

    private async Task<ScrapeRequest?> ReadAsync()
    {
        var request = Read();
        if (request is null && _errors.ContainsKey("url") && _bar is not null) await _bar.FocusFieldAsync();

        return request;
    }

    // Null for a draft that is no request yet, whose fields then say why
    private ScrapeRequest? Read()
    {
        var problems = new DraftProblems();
        var request = Draft.Read(problems);
        _errors = problems.ByField;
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
        if (_bar is not null) await _bar.FocusFieldAsync();
    }

    // What was wrong may be right now; the next run finds out
    private Task ChangedAsync()
    {
        _errors = PlaygroundErrors.None;
        return OnChanged.InvokeAsync();
    }
}
