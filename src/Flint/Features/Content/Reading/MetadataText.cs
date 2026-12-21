namespace Flint.Features.Content.Reading;

public static class MetadataText
{
    public const int MaxLength = 2_000;

    /// <summary>The value trimmed and cut, or null when nothing is left.</summary>
    public static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed)) return null;

        return trimmed.Length <= MaxLength
            ? trimmed
            : trimmed[..MaxLength];
    }
}
