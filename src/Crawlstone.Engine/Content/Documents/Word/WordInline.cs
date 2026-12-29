using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Drawing = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using OfficeMath = DocumentFormat.OpenXml.Math.OfficeMath;

namespace Crawlstone.Engine.Content.Documents.Word;

/// <summary>
/// Collects the text of a paragraph as a reader sees it: with insertions, without deletions.
/// </summary>
public sealed partial class WordInline(MainDocumentPart main, WordStyles styles, WordNotes notes)
{
    // What the SDK puts in the place of an address it can't read
    private const string Rewritten = "rewritten://";

    private readonly List<WordText> _texts = [];

    // The text that goes on, whose look is the last one's; joined once, since a paragraph may have 100,000 pieces
    private readonly StringBuilder _open = new();

    private WordText? _look;

    // Of the fields that are open, each within the one before it
    private readonly Stack<Field> _fields = [];

    public IReadOnlyList<WordText> Texts => _texts;

    /// <summary>
    /// Text boxes of the paragraph, which are written after it.
    /// </summary>
    public List<TextBoxContent> Boxes { get; } = [];

    public WordInline Read(OpenXmlElement parent)
    {
        ReadChildren(parent, null);
        EndText();

        return this;
    }

    private void ReadChildren(OpenXmlElement parent, string? link)
    {
        foreach (var child in parent.ChildElements)
        {
            ReadChild(child, link);
        }
    }

    private void ReadChild(OpenXmlElement child, string? link)
    {
        switch (child)
        {
            case Run run:
                if (!styles.IsHidden(run)) ReadRun(run, link);
                break;
            case Hyperlink hyperlink:
                ReadChildren(hyperlink, AddressOf(hyperlink) ?? link);
                break;
            case OfficeMath:
                Add(new WordText(child.InnerText, false, false, link));
                break;
            case InsertedRun or MoveToRun or SdtRun or SdtContentRun or SimpleField or CustomXmlRun
                or DocumentFormat.OpenXml.Math.Paragraph or BidirectionalEmbedding or BidirectionalOverride:
                ReadChildren(child, link);
                break;

            case OpenXmlUnknownElement { LocalName: "smartTag" }:
                ReadChildren(WithoutSmartTag(child), link);
                break;
        }
    }

    // Word 2003 marked places and dates this way. The SDK knows neither the mark nor, within it, the runs
    private static SdtContentRun WithoutSmartTag(OpenXmlElement mark) =>
        new()
        {
            InnerXml = mark.InnerXml
        };

    private void ReadRun(Run run, string? link)
    {
        var look = new WordText("", styles.IsBold(run), styles.IsItalic(run), null)
        {
            IsStruck = styles.IsStruck(run)
        };

        foreach (var child in run.ChildElements)
        {
            if (child is FieldChar mark) MoveField(mark);
            else if (child is FieldCode code && _fields.TryPeek(out var field)) field.Code += code.Text;

            // The code of a field is no text, its result is
            if (_fields.Any(open => !open.HasResult)) continue;

            var address = link ?? _fields.Select(open => open.Address).FirstOrDefault(found => found is not null);
            if (TextOf(child) is { Length: > 0 } text) Add(look with { Text = text, Link = address });
        }
    }

    private string? TextOf(OpenXmlElement child) =>
        child switch
        {
            Text text => text.Text,
            TabChar => " ",
            Break mark => mark.Type?.Value == BreakValues.Page ? null : "\n",
            CarriageReturn => "\n",
            NoBreakHyphen => "\u2011",
            Ruby ruby => ruby.GetFirstChild<RubyBase>()?.InnerText,
            FootnoteReference note => notes.Footnote(note.Id?.Value),
            EndnoteReference note => notes.Endnote(note.Id?.Value),
            DocumentFormat.OpenXml.Wordprocessing.Drawing or Picture or AlternateContent => ReadPicture(child),
            _ => null
        };

    // A picture gives the text that describes it, a box its paragraphs
    private string? ReadPicture(OpenXmlElement picture)
    {
        // What a program reads that knows the newer kind, not the copy for the others
        var shown = (OpenXmlElement?)picture.GetFirstChild<AlternateContentChoice>() ?? picture;
        var boxes = shown
            .Descendants<TextBoxContent>()
            .ToList();
        Boxes.AddRange(boxes.Where(box => !box.Ancestors<TextBoxContent>().Any(boxes.Contains)));

        var description = shown.Descendants<Drawing.DocProperties>().FirstOrDefault()?.Description?.Value;
        return boxes.Count == 0 && !string.IsNullOrWhiteSpace(description)
            ? $"[{description.Trim()}]"
            : null;
    }

    private void Add(WordText text)
    {
        if (_look?.LooksLike(text) != true) EndText();

        _look = text;
        _open.Append(text.Text);
    }

    private void EndText()
    {
        if (_look is { } look) _texts.Add(look with { Text = _open.ToString() });

        _look = null;
        _open.Clear();
    }

    // A place within the document has no address of its own, and one that was no address has lost it
    private string? AddressOf(Hyperlink link)
    {
        if (link.Id?.Value is not { } id) return null;

        var address = main.HyperlinkRelationships
            .FirstOrDefault(found => found.Id == id)
            ?.Uri.OriginalString;

        return address?.StartsWith(Rewritten, StringComparison.Ordinal) == true
            ? null
            : address;
    }

    private void MoveField(FieldChar mark)
    {
        if (mark.FieldCharType?.Value == FieldCharValues.Begin)
        {
            _fields.Push(new Field());
        }
        else if (mark.FieldCharType?.Value == FieldCharValues.End)
        {
            _fields.TryPop(out _);
        }
        else if (_fields.TryPeek(out var field))
        {
            field.HasResult = true;
            field.Address = Address().Match(field.Code) is { Success: true } link ? link.Groups[1].Value : null;
        }
    }

    [GeneratedRegex("""^\s*HYPERLINK\s+"([^"]+)"\s*(\\|$)""", RegexOptions.IgnoreCase)]
    private static partial Regex Address();

    private sealed class Field
    {
        public string Code { get; set; } = "";

        public string? Address { get; set; }

        public bool HasResult { get; set; }
    }
}
