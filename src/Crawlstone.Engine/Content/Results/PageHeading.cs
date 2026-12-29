namespace Crawlstone.Engine.Content.Results;

/// <summary>
/// A heading of a page.
/// </summary>
/// <param name="Level">1 for <c>h1</c> to 6 for <c>h6</c>.</param>
/// <param name="Text">Its text on one line, cut at 1,000 characters.</param>
public sealed record PageHeading(int Level, string Text);
