using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Crawlstone.Engine.Content.Documents.Word;

/// <summary>
/// Writes the blocks of a Word document as HTML: headings, paragraphs, lists and tables.
/// </summary>
public sealed class WordWriter
{
    private readonly DocumentHtml _html;

    private readonly MainDocumentPart _main;

    private readonly WordStyles _styles;

    private readonly WordNumbering _numbering;

    private readonly WordNotes _notes;

    // The lists that are open, each in an item of the one before it
    private Stack<OpenList> _lists = [];

    // Of the note whose first paragraph comes next
    private string _mark = "";

    // The large first letter of the paragraph that comes next, which Word keeps as one of its own
    private string _dropCap = "";

    public WordWriter(MainDocumentPart main, DocumentHtml html)
    {
        _main = main;
        _html = html;
        _notes = new WordNotes(main);
        _styles = new WordStyles(main.StyleDefinitionsPart?.Styles);
        _numbering = new WordNumbering(main.NumberingDefinitionsPart?.Numbering);
    }

    public void Write(Body body)
    {
        WriteBlocks(body);

        // A note may name another one, which then comes last
        for (var index = 0; index < _notes.Named.Count; index++)
        {
            _mark = WordNotes.MarkOf(index) + " ";
            WriteBlocks(_notes.Named[index]);
        }
    }

    // Lists of a cell or a box are its own
    private void WriteBlocks(OpenXmlElement parent)
    {
        var outer = _lists;
        _lists = [];

        WriteChildren(parent);
        CloseLists(0);
        _lists = outer;
    }

    private void WriteChildren(OpenXmlElement parent)
    {
        foreach (var child in parent.ChildElements)
        {
            if (child is Paragraph paragraph) WriteParagraph(paragraph);
            else if (child is Table table) WriteTable(table);
            else if (child is SdtBlock or SdtContentBlock or CustomXmlBlock) WriteChildren(child);
        }

        WriteDropCap();
    }

    private void WriteParagraph(Paragraph paragraph)
    {
        var label = _numbering.Next(_styles.NumberingOf(paragraph));
        var inline = new WordInline(_main, _styles, _notes).Read(paragraph);

        if (inline.Boxes.Count == 0 && IsDropCap(paragraph))
        {
            _dropCap += string.Concat(inline.Texts.Select(text => text.Text)).TrimStart();
            return;
        }

        if (inline.Texts.Any(text => !string.IsNullOrWhiteSpace(text.Text)))
            WriteText(WithDropCap(inline.Texts), _styles.HeadingLevelOf(paragraph), label);

        foreach (var box in inline.Boxes)
        {
            CloseLists(0);
            WriteBlocks(box);
        }
    }

    private static bool IsDropCap(Paragraph paragraph) =>
        paragraph.ParagraphProperties?.FrameProperties?.DropCap?.Value is { } dropCap
        && dropCap != DropCapLocationValues.None;

    private IReadOnlyList<WordText> WithDropCap(IReadOnlyList<WordText> texts)
    {
        if (_dropCap.Length == 0) return texts;

        var first = texts[0] with { Text = _dropCap + texts[0].Text };
        _dropCap = "";
        return [first, .. texts.Skip(1)];
    }

    // No paragraph came to take it
    private void WriteDropCap()
    {
        if (_dropCap.Length == 0) return;

        CloseLists(0);
        _html.Element("p", _dropCap.TrimEnd());
        _dropCap = "";
    }

    private void WriteText(IReadOnlyList<WordText> texts, int? heading, WordLabel? label)
    {
        if (heading is { } level)
        {
            CloseLists(0);
            _html.Raw($"<h{level}>").Text(NumberOf(label));
            WriteInline([.. texts.Select(text => text with { IsBold = false })]);
            _html.Raw($"</h{level}>\n");
        }
        else if (label is not null)
        {
            OpenItem(label);
            if (label.Text is not null) _html.Text(label.Text + " ");
            WriteInline(texts);
        }
        else
        {
            CloseLists(0);
            _html.Raw("<p>").Text(_mark);
            _mark = "";
            WriteInline(texts);
            _html.Raw("</p>\n");
        }
    }

    private static string NumberOf(WordLabel? label)
    {
        if (label is null) return "";

        return label.Number is { } number
            ? $"{number}. "
            : $"{label.Text} ".TrimStart();
    }

    private void OpenItem(WordLabel label)
    {
        var name = label.Number is null ? "ul" : "ol";
        CloseLists(label.Level + 1);

        // An item far in may come first, then it stands as far in as the lists that are there
        if (_lists.TryPeek(out var open) && open == new OpenList(name, label.Level))
        {
            _html.Raw("</li>\n");
        }
        else
        {
            CloseLists(label.Level);
            _html.Raw(label.Number is { } start && start != 1 ? $"\n<ol start=\"{start}\">" : $"\n<{name}>");
            _lists.Push(new OpenList(name, label.Level));
        }

        _html.Raw("<li>");
    }

    // Those of this level and further in
    private void CloseLists(int level)
    {
        while (_lists.TryPeek(out var open) && open.Level >= level)
        {
            _html.Raw($"</li></{_lists.Pop().Name}>\n");
        }
    }

    private void WriteInline(IReadOnlyList<WordText> texts)
    {
        foreach (var text in texts)
        {
            // Emphasis around a space is none in Markdown
            var inner = text.Text.Trim();
            var start = text.Text.Length - text.Text.TrimStart().Length;

            WriteLines(text.Text[..start]);
            if (inner.Length > 0) WriteStyled(text with { Text = inner });
            WriteLines(text.Text[(start + inner.Length)..]);
        }
    }

    private void WriteStyled(WordText text)
    {
        if (text.Link is not null) _html.LinkStart(text.Link);
        if (text.IsBold) _html.Raw("<strong>");
        if (text.IsItalic) _html.Raw("<em>");
        if (text.IsStruck) _html.Raw("<del>");
        WriteLines(text.Text);
        if (text.IsStruck) _html.Raw("</del>");
        if (text.IsItalic) _html.Raw("</em>");
        if (text.IsBold) _html.Raw("</strong>");
        if (text.Link is not null) _html.Raw("</a>");
    }

    private void WriteLines(string text)
    {
        var lines = text.Split('\n');

        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0) _html.Raw("<br>");
            _html.Text(lines[index]);
        }
    }

    private void WriteTable(Table table)
    {
        CloseLists(0);
        WriteDropCap();
        var rows = WordTable.RowsOf(table);

        // A frame around text is no table
        if (rows is [[{ Cell: { } only }]])
        {
            WriteBlocks(only);
            return;
        }

        _html.Raw("<table>");

        for (var index = 0; index < rows.Count; index++)
        {
            _html.Raw("<tr>");
            WriteCells(rows[index], index == 0 ? "th" : "td");
            _html.Raw("</tr>\n");
        }

        _html.Raw("</table>\n");
    }

    private void WriteCells(IReadOnlyList<WordCell> cells, string name)
    {
        foreach (var cell in cells)
        {
            _html.Raw($"<{name} colspan=\"{cell.Columns}\" rowspan=\"{cell.Rows}\">");
            if (cell.Cell is not null) WriteBlocks(cell.Cell);
            _html.Raw($"</{name}>");
        }
    }

    private sealed record OpenList(string Name, int Level);
}
