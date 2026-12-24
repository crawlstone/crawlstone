namespace Crawlstone.Engine.Features.Content.Documents.Word;

/// <summary>
/// What stands before an item: nothing for a bullet, the number of a plain numbered list, or any other text such as
/// `2.1` or `(a)`.
/// </summary>
public sealed record WordLabel(int Level, int? Number, string? Text);
