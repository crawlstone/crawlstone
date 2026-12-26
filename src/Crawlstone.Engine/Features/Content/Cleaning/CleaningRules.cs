namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// How a page is cleaned.
/// </summary>
/// <param name="IsRendered">Whether a browser rendered the page.</param>
/// <param name="RemoveBase64Images">Whether inline image data is replaced by the alt text.</param>
public sealed record CleaningRules(bool IsRendered, bool RemoveBase64Images);
