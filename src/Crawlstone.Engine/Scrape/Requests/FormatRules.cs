using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Scrape.Formats;
using FluentValidation;

namespace Crawlstone.Engine.Scrape.Requests;

internal static class FormatRules
{
    public const string QualityOfPng = "Only a jpeg or webp screenshot has a quality.";

    private const int MaxFormats = 20;

    private const int WidestWindow = 7_680;

    private const int FarthestPixel = 65_000;

    private const int MostPixels = 40_000_000;

    private const int LongestSideOfWebp = 16_383;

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
            { Quality: not null, Format: ImageFormat.Png } => QualityOfPng,
            { Format: ImageFormat.Webp, Clip: { } clip } when Math.Max(clip.Width, clip.Height) > LongestSideOfWebp =>
                $"A webp screenshot can have up to {LongestSideOfWebp} pixels on each side.",
            _ => ProblemOf(screenshot.Quality, screenshot.Viewport, WidestWindow)
                ?? ProblemOf(screenshot.FullPage, screenshot.Selector, screenshot.Clip)
        };

    // Shared with the screenshot of an action
    public static string? ProblemOf(bool isWhole, string? selector, ImageClip? clip) =>
        (isWhole, selector, clip) switch
        {
            (_, not null, not null) or (true, not null, _) or (true, _, not null) =>
                "A screenshot shows the full page, one `selector` or one `clip`.",
            (_, _, { } part) when !IsPossible(part) =>
                $"The `clip` of a screenshot must lie within the first {FarthestPixel} pixels and be at least 1 wide "
                + "and high.",
            (_, _, { } part) when part.Width * part.Height > MostPixels =>
                "The `clip` of a screenshot can have up to 40 million pixels.",
            _ => SelectorRules.ProblemOf(selector)
        };

    private static bool IsPossible(ImageClip clip) =>
        clip is
        {
            X: >= 0 and <= FarthestPixel,
            Y: >= 0 and <= FarthestPixel,
            Width: >= 1 and <= FarthestPixel,
            Height: >= 1 and <= FarthestPixel
        };

    // Shared with the screenshot of an action
    public static string? ProblemOf(int? quality, Viewport? viewport, int widest = 3_840) =>
        (quality, viewport) switch
        {
            ( < 1 or > 100, _) => "The quality of a screenshot must be between 1 and 100.",
            (_, { } window) when window.Width < 240 || window.Width > widest =>
                $"The viewport must be 240 to {widest} wide.",
            (_, { Height: < 240 or > 4_320 }) => "The viewport must be 240 to 4320 high.",
            _ => null
        };
}
