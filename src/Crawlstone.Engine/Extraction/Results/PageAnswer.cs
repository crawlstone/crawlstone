namespace Crawlstone.Engine.Extraction.Results;

/// <summary>
/// What a language model answered to a caller's words about a page.
/// </summary>
/// <param name="Text">The answer or the passages, empty when the page has no fitting passage.</param>
/// <param name="Usage">Tokens the answer took.</param>
/// <param name="Warnings">Sentences for the caller, such as that the end of a long page was left out.</param>
public sealed record PageAnswer(
    string Text,
    ModelUsage Usage,
    IReadOnlyList<string> Warnings
);
