using System.Globalization;
using Crawlstone.Dashboard.Formats;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Dashboard.Activity.Formats;

// How the log page words what a record holds
internal static class RequestWords
{
    private static readonly IReadOnlyDictionary<string, ErrorCode> Codes =
        Enum.GetValues<ErrorCode>().ToDictionary(code => ErrorCatalog.Of(code).Code);

    public static string ReasonOf(string? errorCode) =>
        errorCode is not null && Codes.TryGetValue(errorCode, out var code)
            ? code.Label
            : "Unknown reason";

    public static string ResultOf(RequestRecord record) =>
        record.HasStartedJob
            ? "Started"
            : record.Outcome.Label;

    public static string TargetLabelOf(RequestKind kind) =>
        kind switch
        {
            RequestKind.Search => "Query",
            RequestKind.Parse => "File",
            _ => "Address"
        };

    public static string TokensOf(ModelUsage tokens) =>
        string.Create(CultureInfo.CurrentCulture, $"{tokens.Input:N0} read, {tokens.Output:N0} written");

    // In the units of a proxy's bill
    public static string TrafficOf(long bytes) =>
        bytes switch
        {
            < 1_000 => string.Create(CultureInfo.CurrentCulture, $"{bytes} bytes"),
            < 1_000_000 => string.Create(CultureInfo.CurrentCulture, $"{bytes / 1_000.0:0} KB"),
            _ => string.Create(CultureInfo.CurrentCulture, $"{bytes / 1_000_000.0:0.0} MB")
        };

    public static string CacheOf(string? cache) =>
        cache switch
        {
            "hit" => FetchWords.FromCache,
            "miss" => "Not cached",
            "bypass" => "Skipped",
            _ => ""
        };

    public static string FetchedBy(RequestRecord record) =>
        record.Fetch switch
        {
            // The rung is the one that got it once, not now
            { Cache: "hit" } => FetchWords.FromCache,
            { Rung: { } rung } => rung.Label,
            _ => ""
        };

    public static Uri? PlaygroundOf(RequestRecord record)
    {
        if (record.Target is not { } target) return null;

        var link = record.Kind switch
        {
            RequestKind.Scrape => $"./playground?url={Uri.EscapeDataString(target)}",
            RequestKind.Search => $"./playground?tab=search&q={Uri.EscapeDataString(target)}",
            _ => null
        };

        return link is null
            ? null
            : new Uri(link, UriKind.Relative);
    }
}
