using Crawlstone.Components.Words;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Views;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Features.Jobs.Pages;

// Why a page failed or was left out, in words; its code is never shown
internal static class PageProblems
{
    private static readonly Dictionary<string, ErrorCode> Codes =
        Enum.GetValues<ErrorCode>().ToDictionary(code => ErrorCatalog.Of(code).Code);

    public static string? LabelOf(string? errorCode) =>
        errorCode switch
        {
            null => null,
            "duplicate" => "Same page as another",
            "out_of_scope" => "Outside the crawl",
            _ => Codes.TryGetValue(errorCode, out var code) ? code.Label : "Couldn't be scraped"
        };

    /// <summary>The words and the sentence that goes with them, or null for a page without a problem.</summary>
    public static string? Of(JobPageRow page) =>
        (LabelOf(page.ErrorCode), page.Error is { } raw ? BrowserErrorCodes.Without(raw) : null) switch
        {
            (null, null) => AnswerOf(page.StatusCode),
            (null, var error) => error,
            (var label, null) => label,
            // The sentence of a refusal by robots.txt says what the label says
            (_, { } error) when error.StartsWith("robots.txt ", StringComparison.Ordinal) => error,
            var (label, error) => $"{label}. {error}"
        };

    // The page counts as fetched, but what came is the site's error page
    private static string? AnswerOf(int? status) =>
        status switch
        {
            404 or 410 => $"The site has no such page. It answered HTTP {status}.",
            401 or 403 => $"The site refused access. It answered HTTP {status}.",
            >= 500 => $"The site had an error. It answered HTTP {status}.",
            >= 400 => $"The site answered HTTP {status}.",
            _ => null
        };
}
