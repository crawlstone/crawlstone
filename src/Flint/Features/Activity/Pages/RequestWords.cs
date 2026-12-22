using System.Globalization;
using Flint.Components.Words;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Activity.Pages;

// How the log page words what a record holds
internal static class RequestWords
{
    private static readonly IReadOnlyDictionary<string, ErrorCode> Codes =
        Enum.GetValues<ErrorCode>().ToDictionary(code => ErrorCatalog.Of(code).Code);

    public static string ReasonOf(string? errorCode) =>
        errorCode is not null && Codes.TryGetValue(errorCode, out var code)
            ? code.Label
            : "Unknown reason";

    public static string DurationOf(long milliseconds) => DurationOf(TimeSpan.FromMilliseconds(milliseconds));

    public static string DurationOf(TimeSpan duration) =>
        duration.TotalSeconds switch
        {
            < 1 => string.Create(CultureInfo.CurrentCulture, $"{duration.TotalMilliseconds:0} ms"),
            < 60 => string.Create(CultureInfo.CurrentCulture, $"{duration.TotalSeconds:0.0} s"),
            _ => string.Create(CultureInfo.CurrentCulture, $"{duration.TotalMinutes:0.0} min")
        };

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
