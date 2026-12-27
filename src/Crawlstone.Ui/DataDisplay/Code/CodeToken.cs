namespace Crawlstone.Ui.DataDisplay.Code;

/// <summary>
/// A piece of code in one color.
/// </summary>
/// <param name="Kind">What it is (<c>keyword</c>, <c>text</c>, …), <c>null</c> for plain code.</param>
/// <param name="Text">The piece as it stands in the code.</param>
public readonly record struct CodeToken(string? Kind, string Text);
