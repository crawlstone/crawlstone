namespace Crawlstone.Engine.Features.Content.Documents.Word;

// Text of one look, which Word often cuts into many runs
public sealed record WordText(string Text, bool IsBold, bool IsItalic, string? Link)
{
    // Crossed out, so it no longer holds
    public bool IsStruck { get; init; }

    public bool LooksLike(WordText other) =>
        IsBold == other.IsBold && IsItalic == other.IsItalic && IsStruck == other.IsStruck && Link == other.Link;
}
