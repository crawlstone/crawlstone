using System.Globalization;
using Crawlstone.Engine.Search.Requests;

namespace Crawlstone.Engine.Search.Providers;

// What Google's own parameters take, for the providers that pass them on
internal static class GoogleTerms
{
    // Google lists these two under other codes than SearXNG and Brave
    public static string? LanguageOf(string? language) =>
        language?.ToLowerInvariant() switch
        {
            "nb" => "no",
            "zh" => "zh-cn",
            var other => other
        };

    public static string? TimeFilterOf(TimeRange? range) =>
        range switch
        {
            null => null,
            { Preset: TimeRangePreset.Day } => "qdr:d",
            { Preset: TimeRangePreset.Week } => "qdr:w",
            { Preset: TimeRangePreset.Month } => "qdr:m",
            { Preset: TimeRangePreset.Year } => "qdr:y",
            _ => string.Create(
                CultureInfo.InvariantCulture, $"cdr:1,cd_min:{range.From:MM/dd/yyyy},cd_max:{range.To:MM/dd/yyyy}")
        };
}
