using System.Text;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Writes lines of a typewriter font as code, every character in its column.
/// </summary>
public static class PdfCode
{
    // A word placed further out is no character of a line
    private const int MaxColumn = 400;

    public static string TextOf(IReadOnlyList<PdfLine> lines)
    {
        var words = lines
            .SelectMany(line => line.Words)
            .ToList();
        var left = words.Min(word => word.Start);
        var width = words
            .GroupBy(word => Math.Round(word.Advance, 1))
            .MaxBy(widths => widths.Sum(word => word.Text.Length))!
            .Average(word => word.Advance);
        var text = new StringBuilder();

        for (var index = 0; index < lines.Count; index++)
        {
            if (index > 0) text.Append(IsAfterBlank(lines, index) ? "\n\n" : "\n");
            text.Append(LineOf(lines[index], left, Math.Max(width, 0.1)));
        }

        return text.ToString();
    }

    private static StringBuilder LineOf(PdfLine line, double left, double width)
    {
        var text = new StringBuilder();

        foreach (var word in line.Words)
        {
            var column = Math.Min((int)Math.Round((word.Start - left) / width), MaxColumn);
            if (text.Length > 0 && column < text.Length) column = text.Length + 1;

            text.Append(' ', Math.Max(0, column - text.Length)).Append(word.Text);
        }

        return text;
    }

    private static bool IsAfterBlank(IReadOnlyList<PdfLine> lines, int index) =>
        lines[index - 1].Baseline - lines[index].Baseline > 1.8 * lines[index].Size;
}
