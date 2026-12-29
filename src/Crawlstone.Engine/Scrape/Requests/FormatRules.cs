using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Scrape.Formats;
using FluentValidation;

namespace Crawlstone.Engine.Scrape.Requests;

internal static class FormatRules
{
    private const int MaxFormats = 20;

    public static IRuleBuilderOptionsConditions<T, IReadOnlyList<FormatRequest>> Formats<T>(
        this IRuleBuilder<T, IReadOnlyList<FormatRequest>> rule) =>
        rule
            .Must(formats => formats.Count is > 0 and <= MaxFormats)
            .WithMessage($"A request needs between 1 and {MaxFormats} formats.")
            .Must(formats => formats.All(format => format is not null))
            .WithMessage("A format can't be null.")
            .Must(formats => formats.DistinctBy(format => format.GetType()).Count() == formats.Count)
            .WithMessage("Each format can be asked for once.")
            .HasNoProblem(FirstProblemOf);

    private static string? FirstProblemOf(IReadOnlyList<FormatRequest> formats) =>
        formats
            .Select(ProblemOf)
            .FirstOrDefault(problem => problem is not null);

    private static string? ProblemOf(FormatRequest format) =>
        format switch
        {
            ScreenshotFormat screenshot => ProblemOf(screenshot),
            AttributesFormat attributes => SelectorRules.ProblemOf(attributes.Selectors),
            JsonFormat json => JsonQueryRules.ProblemOf(new JsonQuery(json.Schema, json.Prompt)),
            QuestionFormat question => JsonQueryRules.ProblemOf("question", "question", question.Question),
            HighlightsFormat highlights => ProblemOf(highlights),
            _ => null
        };

    private static string? ProblemOf(HighlightsFormat highlights) =>
        highlights.MaxCharacters is < 100 or > 20_000
            ? "The `maxCharacters` of `highlights` must be between 100 and 20000."
            : JsonQueryRules.ProblemOf("highlights", "query", highlights.Query);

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
