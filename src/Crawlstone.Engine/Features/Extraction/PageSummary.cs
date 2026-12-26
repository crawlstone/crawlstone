namespace Crawlstone.Engine.Features.Extraction;

/// <summary>
/// A language model's summary of a page.
/// </summary>
/// <param name="Text">The summary, in the language of the page.</param>
/// <param name="Usage">Tokens the summary took.</param>
/// <param name="Warnings">Sentences for the caller, such as that the end of a long page was left out.</param>
public sealed record PageSummary(
    string Text,
    ModelUsage Usage,
    IReadOnlyList<string> Warnings
);
