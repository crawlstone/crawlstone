using System.Globalization;
using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// What a line of a list starts with: a bullet, a number or a letter.
/// </summary>
/// <param name="Text">Number or letter as written, empty for a bullet.</param>
/// <param name="Number">Value of a numbered item, else <c>null</c>.</param>
public sealed partial record PdfMarker(string Text, int? Number)
{
    // The last ones are those of Symbol and Wingdings, in a font whose name does not tell
    private const string Bullets = "•‣◦▪▫●○■□➢➤✓✔❖❑❒◆–—-*·∙\uf0b7\uf0a7\uf0d8\uf0fc\uf076";

    /// <summary>
    /// The marker of a line, or null when it is no item.
    /// </summary>
    public static PdfMarker? Of(PdfLine line)
    {
        if (line.Words.Count < 2) return null;

        var text = line.Words[0].Text;
        if (IsBulletOf(line)) return new PdfMarker("", null);
        if (Digits().Match(text) is { Success: true } digits) return new PdfMarker(text, NumberOf(digits));

        return Letters().IsMatch(text)
            ? new PdfMarker(text, null)
            : null;
    }

    /// <summary>
    /// Whether the marker is a bullet.
    /// </summary>
    public bool IsBullet => Text.Length == 0;

    // Word writes the bullet of its second level as an `o` of Courier
    private static bool IsBulletOf(PdfLine line)
    {
        var first = line.Words[0];

        return first.Text.Length == 1
            && (Bullets.Contains(first.Text) || (first.Text == "o" && first.IsFixed && !line.IsFixed));
    }

    private static int NumberOf(Match digits) =>
        int.Parse(digits.Groups["number"].ValueSpan, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^\(?(?<number>[0-9]{1,3})[.)]$")]
    private static partial Regex Digits();

    [GeneratedRegex(@"^(\([a-z]{1,4}\)|[a-z]\)|[ivx]{2,4}[.)])$")]
    private static partial Regex Letters();
}
