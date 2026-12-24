using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Features.Playground.Results;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Features.Playground.Pages;

/// <summary>A scraped page, of a scrape or of a hit of a search.</summary>
public sealed partial class ScrapeResultView
{
    private const int FirstRefusal = 400;

    private ScrapeResult? _shown;

    private string? _format;

    private string? _rendered;

    private bool _isSource;

    private bool _isTooComplex;

    [Parameter, EditorRequired]
    public ScrapeResult Result { get; set; } = null!;

    private bool IsRendering => _rendered is null && !_isTooComplex && !_isSource;

    private bool IsRefusal => Result.StatusCode >= FirstRefusal;

    // One attempt that worked is what the line above says already
    private bool HasDetour =>
        Result.Fetch.Cache is not CacheStatus.Hit
        && Result.Fetch.Attempts is not ([] or [{ Outcome: AttemptOutcome.Ok }]);

    protected override async Task OnParametersSetAsync()
    {
        if (_shown == Result) return;

        var result = _shown = Result;
        _rendered = null;
        _isTooComplex = false;
        if (result.Markdown is not { Length: > 0 } markdown) return;

        // Off the circuit, since a long page takes a moment
        var rendered = await Task.Run(() => SafeMarkdown.Render(ShownText.Of(markdown)));
        if (_shown != result) return;

        _rendered = rendered;
        _isTooComplex = rendered is null;
    }

    // Without dots, so nothing takes the end of the host for the file's ending, and without the colons of IPv6
    private string FileHost => Result.FinalUrl.IdnHost.Replace('.', '-').Replace(':', '-');

    private string FileNameOf(string extension) => $"{FileHost}.{extension}";
}
