namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// One format of a scraped page as text.
/// </summary>
/// <param name="Title">The name of the format, such as <c>Markdown</c>.</param>
/// <param name="Language">What the text is highlighted as, such as <c>json</c>.</param>
/// <param name="Text">The text, cut where it is too long to show.</param>
/// <param name="IsCut">Whether the text was cut.</param>
public sealed record PageText(string Title, string Language, string Text, bool IsCut);
