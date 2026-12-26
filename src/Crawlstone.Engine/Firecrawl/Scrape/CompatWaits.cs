using System.Globalization;
using System.Text.Json;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Firecrawl.Requests;

namespace Crawlstone.Engine.Firecrawl.Scrape;

internal static class CompatWaits
{
    private const string Field = "waitFor";

    // The options with the wait: a number of milliseconds, also as a string, or a selector
    public static BrowserOptions Apply(BrowserOptions options, JsonElement? waitFor)
    {
        if (waitFor is not { } sent) return options;

        if (MillisecondsOf(sent) is { } milliseconds)
            return options with
            {
                WaitForMs = milliseconds
            };

        return sent.ValueKind is JsonValueKind.String
            ? options with
            {
                WaitForSelector = sent.GetString()
            }
            : throw CompatRefusals.Of(Field, $"`{Field}` must be a number of milliseconds or a selector.");
    }

    private static int? MillisecondsOf(JsonElement sent)
    {
        var isNumber = sent.ValueKind is JsonValueKind.Number or JsonValueKind.String;

        return isNumber
            && int.TryParse(
                sent.ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var milliseconds)
            ? milliseconds
            : null;
    }
}
