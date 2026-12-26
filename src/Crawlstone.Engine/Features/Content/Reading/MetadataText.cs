using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Reading;

public static class MetadataText
{
    public const int MaxLength = 2_000;

    /// <summary>
    /// The value without control characters, trimmed and cut, or null when nothing is left.
    /// </summary>
    public static string? Clean(string? value)
    {
        var trimmed = Readable(value)?.Trim();
        if (string.IsNullOrEmpty(trimmed)) return null;

        return trimmed.Length <= MaxLength
            ? trimmed
            : trimmed[..MaxLength];
    }

    // PostgreSQL takes no U+0000 in JSON, and the others say nothing; a line break still keeps two words apart
    private static string? Readable(string? value)
    {
        if (value is null || !value.Any(char.IsControl)) return value;

        var readable = value.Where(character => !char.IsControl(character) || char.IsWhiteSpace(character));
        return SpacedText.Of(string.Concat(readable));
    }
}
