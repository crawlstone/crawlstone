using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Extraction;

/// <summary>
/// Every way a model lets a page down, in words for the caller. None quotes the provider, whose messages can repeat
/// the key or the prompt, and none carries its exception along.
/// </summary>
internal static class ModelFailures
{
    private const string DoesNotFit = "The language model's answer does not fit what was asked for:";

    public static CrawlstoneException NotConfigured() =>
        new(new CrawlstoneError(
            ErrorCode.LlmUnavailable,
            "No language model is set up. An administrator can add one in the dashboard under Settings, LLM.")
        {
            NotConfigured = true
        });

    public static CrawlstoneException TimedOut(TimeSpan limit) =>
        new(new CrawlstoneError(
            ErrorCode.Timeout, $"The language model did not answer within {limit.TotalSeconds:0.#} seconds."));

    public static CrawlstoneException NoTime() =>
        new(new CrawlstoneError(
            ErrorCode.Timeout, "The page took so long that no time was left for the language model."));

    public static CrawlstoneException NoPlace() =>
        new(new CrawlstoneError(
            ErrorCode.Timeout, "The language model was busy with other pages for all the time that was left."));

    public static CrawlstoneException Stopped() =>
        Unavailable("Crawlstone stopped before a language model could read the page.");

    public static CrawlstoneException Unreachable() => Unavailable("The model provider could not be reached.");

    public static CrawlstoneException Unreadable() =>
        Unavailable("The model provider answered with something Crawlstone can't read.");

    public static CrawlstoneException OfStatus(int status) =>
        Unavailable(status switch
        {
            401 or 403 => "The model provider refused the key.",
            404 => "The model provider knows no such address or model (404).",
            429 => "The model provider has reached its rate limit or quota.",
            >= 500 => $"The model provider failed with the error {status}.",
            _ => $"The model provider refused the request ({status}). Its text or settings may not suit the model."
        });

    public static CrawlstoneException CutOff() =>
        Unprocessable("The language model's answer was longer than the settings allow, and was cut off.");

    public static CrawlstoneException Withheld() => Unprocessable("The language model gave no answer for this page.");

    public static CrawlstoneException NoText() => Unprocessable("The page has no text for a language model to read.");

    public static CrawlstoneException NoRoom() =>
        Unprocessable("The schema and the prompt leave no room for the page within the model's page size.");

    public static CrawlstoneException Unfitting(IReadOnlyList<string> problems) =>
        Unprocessable($"{DoesNotFit} {string.Join(" ", problems)}");

    /// <summary>Whether the model answered, but not in the form of the schema.</summary>
    public static bool IsUnfitting(CrawlstoneError error) =>
        error.Message.StartsWith(DoesNotFit, StringComparison.Ordinal);

    public static CrawlstoneException TooMuchToCheck() =>
        Unprocessable("The language model's answer takes too long to check against this schema.");

    private static CrawlstoneException Unavailable(string message) =>
        new(new CrawlstoneError(ErrorCode.LlmUnavailable, message));

    private static CrawlstoneException Unprocessable(string message) =>
        new(new CrawlstoneError(ErrorCode.Unprocessable, message));
}
