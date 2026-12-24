using System.Globalization;
using Crawlstone.Components.Words;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Features.Activity.Pages;

// How the log page words what a record holds
internal static class RequestWords
{
    private static readonly IReadOnlyDictionary<string, ErrorCode> Codes =
        Enum.GetValues<ErrorCode>().ToDictionary(code => ErrorCatalog.Of(code).Code);

    public static string ReasonOf(string? errorCode) =>
        errorCode is not null && Codes.TryGetValue(errorCode, out var code)
            ? code.Label
            : "Unknown reason";

    public static string TokensOf(ModelUsage tokens) =>
        string.Create(CultureInfo.CurrentCulture, $"{tokens.Input:N0} read, {tokens.Output:N0} written");

    public static string CacheOf(string? cache) =>
        cache switch
        {
            "hit" => "From cache",
            "miss" => "Not cached",
            "bypass" => "Skipped",
            _ => ""
        };

    public static string FetchedBy(RequestRecord record) =>
        record.Fetch switch
        {
            // The rung is the one that got it once, not now
            { Cache: "hit" } => CacheOf("hit"),
            { Rung: { } rung } => rung.Label,
            _ => ""
        };

    public static Uri? PlaygroundOf(RequestRecord record)
    {
        if (record.Target is not { } target) return null;

        var link = record.Kind switch
        {
            RequestKind.Scrape => $"/playground?url={Uri.EscapeDataString(target)}",
            RequestKind.Search => $"/playground?tab=search&q={Uri.EscapeDataString(target)}",
            _ => null
        };

        return link is null
            ? null
            : new Uri(link, UriKind.Relative);
    }
}
