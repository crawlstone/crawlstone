using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Tells the lines of a region that continue a paragraph from those that start one.
/// </summary>
public sealed partial class PdfFlow
{
    // A larger gap than the usual one between lines ends a paragraph
    private const double MaxLeading = 1.3;

    // A first line stands this far in, in sizes of the font
    private const double Indent = 0.8;

    // A sentence that ends before this part of the width ends its paragraph
    private const double ShortLine = 0.8;

    // Lines on each side that show where the text ends, which a quotation does further in
    private const int Around = 4;

    // In sizes of the font, more than a stretched space
    private const double MinRoom = 2;

    private readonly IReadOnlyList<PdfLine> _lines;

    private readonly double _left;

    private readonly double _right;

    private readonly double _leading;

    public PdfFlow(IReadOnlyList<PdfLine> lines)
    {
        _lines = lines;
        _left = lines
            .GroupBy(line => Math.Round(line.Left))
            .MaxBy(lefts => lefts.Count())!.Key;
        _right = lines.Max(line => line.Right);

        // Between lines, in sizes of the font; most of them stand inside a paragraph
        var gaps = Enumerable
            .Range(1, lines.Count - 1)
            .Select(GapAt)
            .Where(gap => gap is > 0.5 and < 3)
            .Order()
            .ToList();
        _leading = gaps.Count > 0 ? gaps[gaps.Count / 3] : 1.2;
    }

    /// <summary>
    /// Whether a line belongs to the paragraph of the one before it.
    /// </summary>
    public bool Continues(int index)
    {
        var isEnded = EndsSentence(index - 1) && _lines[index - 1].Right < _left + ShortLine * (_right - _left);

        return !isEnded && !IsFirst(index) && !IsBroken(index);
    }

    /// <summary>
    /// Whether the word had room on the line before, so the author ended that: a row of a table, an address, a verse.
    /// </summary>
    public bool IsBroken(int index)
    {
        var (word, before) = (_lines[index].Words[0], _lines[index - 1]);
        var around = _lines
            .Skip(Math.Max(0, index - Around))
            .Take(2 * Around);
        var room = around.Max(other => other.Right) - before.Right;

        return room > word.Right - word.Left + MinRoom * before.Size && !before.Text.EndsWith('-');
    }

    /// <summary>
    /// Whether a line stands right below the one before it, in the same size.
    /// </summary>
    public bool IsClose(int index)
    {
        var (line, before) = (_lines[index], _lines[index - 1]);

        return GapAt(index) <= MaxLeading * _leading && Math.Abs(line.Size - before.Size) <= 0.15 * before.Size;
    }

    // Of a paragraph it stands further in than the others, of an entry in a glossary further out
    private bool IsFirst(int index)
    {
        if (index == 0 || !IsClose(index) || Section().IsMatch(_lines[index].Text)) return true;

        if (IsFurtherIn(index, index - 1))
            return index + 1 < _lines.Count && IsClose(index + 1) && IsFurtherIn(index, index + 1);

        return index > 1
            && !char.IsLower(_lines[index].Text[0])
            && IsFurtherIn(index - 1, index)
            && !IsFirst(index - 1)
            && !EndsSentence(index - 2);
    }

    private bool IsFurtherIn(int index, int other) =>
        _lines[index].Left > _lines[other].Left + Indent * _lines[index].Size;

    private bool EndsSentence(int index) => _lines[index].Text[^1] is '.' or '!' or '?' or ':';

    private double GapAt(int index) => (_lines[index - 1].Baseline - _lines[index].Baseline) / _lines[index].Size;

    // An entry of a table of contents, such as `5.2. Field Lines`
    [GeneratedRegex(@"^[0-9]+(\.[0-9]+)+\.? \p{Lu}")]
    private static partial Regex Section();
}
