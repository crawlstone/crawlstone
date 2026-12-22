namespace Flint.Features.Content.Documents.Word;

// Text of one look, which Word often cuts into many runs
public sealed record WordText(string Text, bool IsBold, bool IsItalic, string? Link)
{
    public bool LooksLike(WordText other) =>
        IsBold == other.IsBold && IsItalic == other.IsItalic && Link == other.Link;
}
