using Crawlstone.Engine.Features;

namespace Crawlstone.Features.Playground.Results;

/// <summary>How much of a long text a page shows, so that it holds up neither the circuit nor the browser.</summary>
internal static class ShownText
{
    public const int MaxLength = 200_000;

    public static bool IsCut(string text) => text.Length > MaxLength;

    /// <summary>The first part, up to the end of a line where there is one near.</summary>
    public static string Of(string text)
    {
        if (!IsCut(text)) return text;

        var line = text.LastIndexOf('\n', MaxLength - 1, MaxLength / 10);
        if (line > 0) return text[..line];

        // Half of a character is none
        return char.IsHighSurrogate(text[MaxLength - 1])
            ? text[..(MaxLength - 1)]
            : text[..MaxLength];
    }
}
