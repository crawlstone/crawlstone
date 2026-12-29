using System.Text.Json;

namespace Crawlstone.Engine.Firecrawl.Requests;

// An unsupported option that changes the result gets a warning; one that changes nothing visible is ignored
internal static class UnsupportedOptions
{
    private static readonly string[] Off = ["false"];

    // What clients tell about themselves
    private static readonly HashSet<string> OfClients =
        new(["auditMetadata", "integration", "origin"], StringComparer.Ordinal);

    private const string OfClientsAlone = "__";

    // With the values that ask for what Crawlstone does anyway
    private static readonly Dictionary<string, string[]> Harmless =
        new(StringComparer.Ordinal)
        {
            ["checkPromptInjection"] = Off,
            ["colorScheme"] = ["light"],
            ["dismissCookies"] = Off,
            ["dismissPopups"] = Off,
            ["domainTools"] = Off,
            ["fastMode"] = ["false", "true"],
            ["ignoreRobotsTxt"] = Off,
            ["includeFrames"] = ["auto", "false"],
            ["onlyCleanContent"] = Off,
            ["profile"] = Off,
            ["prompt"] = [""],
            ["redactPII"] = Off,
            ["robotsUserAgent"] = [""],
            ["threatProtection"] = ["off"],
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
            // Of an action alone, since the format of that name refuses any other
            ["screenshot.format"] = ["png", "jpeg"],
            ["screenshot.settleAnimations"] = ["true"],
            ["json.checkPromptInjection"] = Off,

            ["pdf.blocks"] = Off,
            ["pdf.mode"] = ["auto", "fast"],
            ["pdf.pageMarkers"] = Off,
            ["pdf.pages"] = Off
        };

    // Whether `WarningsOf` judges this option at the top of a request
    public static bool IsKnown(string option) => Harmless.ContainsKey(option);

    // Options at the top of a request, also those nobody knows, whose names the caller made up
    public static IEnumerable<string> WarningsOf(IReadOnlyDictionary<string, JsonElement> options) =>
        options
            .Where(option => IsKnown(option.Key)
                ? IsUnsupported(option.Key, option.Value)
                : option.Value.ValueKind is not JsonValueKind.Null && !IsOfClient(option.Key))
            .Select(option => WarningOf(SentNames.Of(option.Key)));

    // Options of one format, parser or action, which its name tells apart from others
    public static IEnumerable<string> WarningsOf(string owner, JsonElement options) =>
        options.ValueKind is JsonValueKind.Object
            ? options
                .EnumerateObject()
                .Where(option => IsUnsupported($"{owner}.{option.Name}", option.Value))
                .Select(option => WarningOf($"{owner}.{option.Name}"))
            : [];

    private static string WarningOf(string option) => $"Crawlstone does not support `{option}` and ignored it.";

    private static bool IsOfClient(string option) =>
        OfClients.Contains(option) || option.StartsWith(OfClientsAlone, StringComparison.Ordinal);

    // Whether the option, known here, asks for something Crawlstone doesn't do
    public static bool IsUnsupported(string option, JsonElement value)
    {
        var isNull = value.ValueKind is JsonValueKind.Null;
        if (isNull || !Harmless.TryGetValue(option, out var harmless)) return false;

        return !harmless.Contains(WordOf(value), StringComparer.OrdinalIgnoreCase);
    }

    // `{ "mode": "off" }` says no more than `off`
    private static string WordOf(JsonElement value) =>
        value.ValueKind is JsonValueKind.Object && value.TryGetProperty("mode", out var mode)
            ? mode.ToString()
            : value.ToString();
}
