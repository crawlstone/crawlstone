namespace Crawlstone.Engine.Features.Content.Documents.Word;

/// <summary>
/// Text of one look, which Word often cuts into many runs.
/// </summary>
/// <param name="Text">The characters.</param>
/// <param name="IsBold">Whether the text is bold.</param>
/// <param name="IsItalic">Whether the text is italic.</param>
/// <param name="Link">Address the text links to, <c>null</c> when it is no link.</param>
public sealed record WordText(string Text, bool IsBold, bool IsItalic, string? Link)
{
    /// <summary>
    /// Whether the text is crossed out, so it no longer holds.
    /// </summary>
    public bool IsStruck { get; init; }

    /// <summary>
    /// Whether the other text has the same look and link.
    /// </summary>
    public bool LooksLike(WordText other) =>
        IsBold == other.IsBold && IsItalic == other.IsItalic && IsStruck == other.IsStruck && Link == other.Link;
}
