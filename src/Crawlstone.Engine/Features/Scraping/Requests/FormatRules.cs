using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Scraping.Requests;

// Each answers what is wrong as a sentence for the caller, or null
internal static class FormatRules
{
    private const int MaxFormats = 10;

    public static string? ProblemOf(IReadOnlyList<FormatRequest> formats)
    {
        if (formats.Count is 0 or > MaxFormats) return $"A request needs between 1 and {MaxFormats} formats.";
        if (formats.Any(format => format is null)) return "A format can't be null.";
        if (formats.DistinctBy(format => format.GetType()).Count() < formats.Count)
            return "Each format can be asked for once.";

        return formats
            .Select(ProblemOf)
            .FirstOrDefault(problem => problem is not null);
    }

    private static string? ProblemOf(FormatRequest format) =>
        format switch
        {
            ScreenshotFormat screenshot => ProblemOf(screenshot),
            JsonFormat json => JsonQueryRules.ProblemOf(new JsonQuery(json.Schema, json.Prompt)),
            _ => null
        };

    private static string? ProblemOf(ScreenshotFormat screenshot) =>
        screenshot switch
        {
            { Quality: not null, Format: not ImageFormat.Jpeg } => "Only a jpeg screenshot has a quality.",
            _ => ProblemOf(screenshot.Quality, screenshot.Viewport)
        };

    // Shared with the screenshot of an action
    public static string? ProblemOf(int? quality, Viewport? viewport) =>
        (quality, viewport) switch
        {
            ( < 1 or > 100, _) => "The quality of a screenshot must be between 1 and 100.",
            (_, { Width: < 240 or > 3_840 }) => "The viewport must be 240 to 3840 wide.",
            (_, { Height: < 240 or > 4_320 }) => "The viewport must be 240 to 4320 high.",
            _ => null
        };
}
