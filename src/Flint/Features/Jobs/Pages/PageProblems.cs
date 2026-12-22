using Flint.Components.Words;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Jobs.Pages;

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
        (LabelOf(page.ErrorCode), page.Error) switch
        {
            (null, null) => AnswerOf(page.StatusCode),
            (null, var error) => error,
            (var label, null) => label,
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
