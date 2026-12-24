using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Features.Playground.Results;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Features.Playground.Pages;

/// <summary>What a search found. Pictures are only linked to: loading them would tell their sites who looks.</summary>
public sealed partial class SearchResultView
{
    private IReadOnlyList<(SearchSource Source, IReadOnlyList<SearchHit> Hits)> _hits = [];

    private string? _source;

    private SearchHit? _opened;

    [Parameter, EditorRequired]
    public AnsweredSearch Answered { get; set; } = null!;

    [Parameter, EditorRequired]
    public TimeSpan Duration { get; set; }

    /// <summary>Raised with the address of a hit somebody wants to scrape.</summary>
    [Parameter]
    public EventCallback<string> OnScrape { get; set; }

    private SearchResult Result => Answered.Result;

    protected override void OnParametersSet() =>
        _hits = [.. Answered.Sources.Select(source => (source, HitsOf(source)))];

    private IReadOnlyList<SearchHit> HitsOf(SearchSource source) =>
        source switch
        {
            SearchSource.News => [.. Result.News.Select(SearchHit.Of)],
            SearchSource.Images => [.. Result.Images.Select(SearchHit.Of)],
            _ => [.. Result.Web.Select(SearchHit.Of)]
        };

    private void OnSheetChanged(bool open)
    {
        if (!open) _opened = null;
    }
}
