using System.Text.Json;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>
/// Options of Firecrawl that change the result and that Crawlstone does not have. Whoever sets one gets a warning. One
/// that changes nothing a caller could see, such as `integration`, is ignored without a word.
/// </summary>
internal static class UnsupportedOptions
{
    private static readonly string[] Off = ["false"];

    // With the values that ask for what Crawlstone does anyway
    private static readonly Dictionary<string, string[]> Harmless =
        new(StringComparer.Ordinal)
        {
            ["checkPromptInjection"] = Off,
            ["colorScheme"] = ["light"],
            ["dismissCookies"] = Off,
            ["dismissPopups"] = Off,
            ["ignoreRobotsTxt"] = Off,
            ["includeFrames"] = ["auto", "false"],
            ["onlyCleanContent"] = Off,
            ["profile"] = Off,
            ["prompt"] = [""],
            ["redactPII"] = Off,
            ["robotsUserAgent"] = [""],
            ["timeoutBehavior"] = ["fail"],
            ["viewport"] = Off,
            ["webBotAuth"] = Off,

            ["markdown.includeImages"] = ["true"],
            ["markdown.includeLinks"] = ["true"],
            ["markdown.sourcePreference"] = Off,
            ["links.includeText"] = Off,
            ["images.dedupe"] = ["none"],
            ["images.detailed"] = Off,
            ["images.enrich"] = Off,
            ["screenshot.clip"] = Off,
            ["screenshot.selector"] = Off,
            ["screenshot.settleAnimations"] = ["true"],
            ["json.checkPromptInjection"] = Off,

            ["pdf.blocks"] = Off,
            ["pdf.mode"] = ["auto", "fast"],
            ["pdf.pageMarkers"] = Off,
            ["pdf.pages"] = Off,

            ["scroll.maxScrolls"] = ["1"]
        };

    /// <summary>Whether `WarningsOf` judges this option at the top of a request.</summary>
    public static bool IsKnown(string option) => Harmless.ContainsKey(option);

    /// <summary>Options at the top of a request.</summary>
    public static IEnumerable<string> WarningsOf(IReadOnlyDictionary<string, JsonElement> options) =>
        options
            .Where(option => IsUnsupported(option.Key, option.Value))
            .Select(option => WarningOf(option.Key));

    /// <summary>Options of one format, parser or action, which its name tells apart from others.</summary>
    public static IEnumerable<string> WarningsOf(string owner, JsonElement options) =>
        options.ValueKind is JsonValueKind.Object
            ? options
                .EnumerateObject()
                .Where(option => IsUnsupported($"{owner}.{option.Name}", option.Value))
                .Select(option => WarningOf($"{owner}.{option.Name}"))
            : [];

    private static string WarningOf(string option) => $"Crawlstone does not support `{option}` and ignored it.";

    private static bool IsUnsupported(string option, JsonElement value)
    {
        var isNull = value.ValueKind is JsonValueKind.Null;
        if (isNull || !Harmless.TryGetValue(option, out var harmless)) return false;

        return !harmless.Contains(value.ToString(), StringComparer.OrdinalIgnoreCase);
    }
}
