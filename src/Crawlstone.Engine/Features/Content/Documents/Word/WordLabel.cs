namespace Crawlstone.Engine.Features.Content.Documents.Word;

/// <summary>
/// What stands before an item of a list.
/// </summary>
/// <param name="Level">Depth of the item, 0 for the outermost list.</param>
/// <param name="Number">Number of the item in a plain numbered list, else <c>null</c>.</param>
/// <param name="Text">Label of another kind such as <c>2.1</c> or <c>(a)</c>, else <c>null</c>.</param>
public sealed record WordLabel(int Level, int? Number, string? Text);
