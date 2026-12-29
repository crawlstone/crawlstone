using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Content.Documents.Pdf;

/// <summary>
/// Writes pages as HTML headings, paragraphs, lists, code and tables.
/// </summary>
public sealed partial class PdfWriter(PdfStyle style, DocumentHtml html)
{
    // Longer than this, or a sentence, is no heading
    private const int MaxHeading = 200;

    // Turned text of fewer lines is a stamp, however large it is
    private const int MinAside = 3;

    // In sizes of the font, more than a stretched space
    private const double MinCellGap = 2;

    // A line that ends before this part of the width is the last one of its paragraph
    private const double ShortLine = 0.8;

    private readonly PdfParagraph _paragraph = new(style.Vocabulary);

    private readonly PdfLists _lists = new(html);

    // Turned text of the pages so far, which waits until the sentence or the list there has ended
    private List<PdfRegion> _asides = [];

    // The page whose first block is still to come
    private int? _begun;

    /// <summary>
    /// Whether a mark stands before the first block of each page; a page that only goes on with a block has none.
    /// </summary>
    public bool HasMarks { get; init; }

    public void Write(PdfPage page)
    {
        if (HasMarks) _begun = page.Number;

        foreach (var region in page.Regions.Where(region => !region.IsAside))
        {
            if (region.Table is { } table)
                WriteTable(table);
            else
                WriteText(region.Lines);
        }

        _asides.AddRange(page.Regions.Where(region => region.IsAside));
    }

    /// <summary>
    /// Ends what the last page left open.
    /// </summary>
    public void End() => EndText();

    private void WriteText(IReadOnlyList<PdfLine> lines)
    {
        if (lines.Count == 0) return;

        var flow = new PdfFlow(lines);

        for (var index = 0; index < lines.Count;)
        {
            var isNext = !_paragraph.IsEmpty && IsNext(flow, lines[index], index);

            if (HeadingAt(lines, index) is { } heading)
                index = WriteHeading(lines, heading);
            else if (IsCode(lines[index]) && !isNext)
                index = WriteCode(lines, index);
            else
                WriteLine(lines[index++], isNext);
        }
    }

    // The text of an item stands further in than its bullet, or as far
    private bool IsNext(PdfFlow flow, PdfLine line, int index)
    {
        // A sentence goes on in the next column or on the next page
        if (index == 0) return !_paragraph.EndsSentence && char.IsLower(line.Text[0]);

        if (!_lists.IsOpen) return flow.Continues(index);

        // The text after a list often stands as far in as its items
        var isAfterList = !char.IsLower(line.Text[0]) && flow.IsBroken(index);

        return !isAfterList && flow.IsClose(index) && line.Left >= _lists.TextLeft - 2 * line.Size;
    }

    private void WriteLine(PdfLine line, bool isNext)
    {
        if (Leaders().IsMatch(line.Text))
        {
            EndText();
            Mark();
            html.Element("p", Leaders().Replace(line.Text, " … "));
            return;
        }

        var marker = PdfMarker.Of(line);

        // A number in the middle of a sentence may come to stand at the start of a line
        if (marker is not null && (marker.IsBullet || !isNext || _lists.IsOpen || _paragraph.EndsSentence))
            StartItem(line, marker);
        else if (isNext)
            _paragraph.Add(line.Words);
        else
            StartParagraph(line);
    }

    private void StartItem(PdfLine line, PdfMarker marker)
    {
        EndParagraph();
        if (!_lists.IsOpen) Mark();
        _lists.Item(line, marker);
        _paragraph.Add(line.Words.Skip(marker.IsBullet || marker.Number is not null ? 1 : 0));
    }

    private void StartParagraph(PdfLine line)
    {
        EndText();
        Mark();
        _paragraph.Add(line.Words);
    }

    private void Mark()
    {
        if (_begun is { } page && html.Length > 0) html.Raw(PageMark.Of(page));
        _begun = null;
    }

    private void EndText()
    {
        EndParagraph();
        _lists.Close();

        // They are of the pages before the one that has begun
        var (asides, begun) = (_asides, _begun);
        (_asides, _begun) = ([], null);

        foreach (var aside in asides)
        {
            WriteAside(aside);
        }

        _begun = begun;
    }

    private void WriteAside(PdfRegion aside)
    {
        if (aside.Table is { } table)
        {
            WriteTable(table);
        }
        else if (aside.Lines.Count(IsLabel) * 2 > aside.Lines.Count)
        {
            // The names below the columns of a figure make one paragraph, or there would be one for each
            foreach (var line in aside.Lines)
            {
                _paragraph.Add(line.Words);
            }
        }
        else if (aside.Lines.Count >= MinAside && aside.Lines.Count(HasCells) * 2 <= aside.Lines.Count)
        {
            WriteText(aside.Lines);
        }
        else
        {
            foreach (var line in aside.Lines)
            {
                StartParagraph(line);
            }
        }

        EndText();
    }

    // A row of a table without rules
    private static bool HasCells(PdfLine line) =>
        line.Words
            .Zip(line.Words.Skip(1))
            .Any(pair => pair.Second.Left - pair.First.Right > MinCellGap * line.Size);

    // One word, or the same one below each of the figures beside each other
    private static bool IsLabel(PdfLine line) => line.Words.All(word => word.Text == line.Words[0].Text);

    private void EndParagraph()
    {
        if (_paragraph.IsEmpty) return;

        if (_lists.IsOpen)
        {
            _paragraph.WriteTo(html);
            return;
        }

        html.Raw("<p>");
        _paragraph.WriteTo(html);
        html.Raw("</p>\n");
    }

    // The lines of a heading, which goes on in the next line when it filled the first one
    private Range? HeadingAt(IReadOnlyList<PdfLine> lines, int start)
    {
        if (style.HeadingLevelOf(lines[start]) is not { } level) return null;

        var (end, length) = (start + 1, lines[start].Text.Length);

        while (end < lines.Count && GoesOn(lines[end - 1], lines[end], level))
        {
            length += lines[end++].Text.Length + 1;
        }

        var isSentence = lines[end - 1].Text.EndsWith('.');
        return length <= MaxHeading && !isSentence
            ? start..end
            : null;

        bool GoesOn(PdfLine line, PdfLine next, int of) =>
            style.HeadingLevelOf(next) == of
            && Math.Abs(next.Size - line.Size) < 0.5
            && line.Baseline - next.Baseline < 2 * line.Size
            && !Section().IsMatch(next.Text)
            && (of < 3 || line.Width > ShortLine * lines.Max(other => other.Width));
    }

    private int WriteHeading(IReadOnlyList<PdfLine> lines, Range heading)
    {
        EndText();
        Mark();
        var level = style.HeadingLevelOf(lines[heading.Start.Value]);

        foreach (var line in lines.Take(heading))
        {
            _paragraph.Add(line.Words);
        }

        html.Raw($"<h{level}>");
        _paragraph.WriteTo(html);
        html.Raw($"</h{level}>\n");
        return heading.End.Value;
    }

    private bool IsCode(PdfLine line) => line.IsFixed && !style.IsFixed;

    private int WriteCode(IReadOnlyList<PdfLine> lines, int start)
    {
        EndText();
        Mark();
        var code = lines
            .Skip(start)
            .TakeWhile(IsCode)
            .ToList();

        html.Raw("<pre><code>").Text(PdfCode.TextOf(code)).Raw("</code></pre>\n");
        return start + code.Count;
    }

    private void WriteTable(PdfTable table)
    {
        EndText();
        Mark();
        html.Raw("<table>");

        for (var index = 0; index < table.Rows.Count; index++)
        {
            var name = index == 0 ? "th" : "td";
            html.Raw("<tr>");

            foreach (var cell in table.Rows[index])
            {
                WriteCell(cell, name);
            }

            html.Raw("</tr>\n");
        }

        html.Raw("</table>\n");
    }

    private void WriteCell(IReadOnlyList<PdfLine> lines, string name)
    {
        foreach (var line in lines)
        {
            _paragraph.Add(line.Words);
        }

        html.Raw($"<{name}>");
        _paragraph.WriteTo(html);
        html.Raw($"</{name}>");
    }

    // The dots between an entry of a table of contents and its page
    [GeneratedRegex(@"( ?[.·…]){4,} ?")]
    private static partial Regex Leaders();

    // The number a heading starts with
    [GeneratedRegex(@"^([0-9]+|[A-Z])(\.[0-9]+)*\.? ")]
    private static partial Regex Section();
}
