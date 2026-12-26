using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Crawlstone.Engine.Features.Content.Documents.Word;

/// <summary>
/// Footnotes and endnotes in the order the text names them.
/// </summary>
public sealed class WordNotes(MainDocumentPart main)
{
    private readonly Dictionary<long, FootnoteEndnoteType> _footnotes = ById(main.FootnotesPart?.Footnotes);

    private readonly Dictionary<long, FootnoteEndnoteType> _endnotes = ById(main.EndnotesPart?.Endnotes);

    private readonly List<FootnoteEndnoteType> _named = [];

    public IReadOnlyList<FootnoteEndnoteType> Named => _named;

    public string? Footnote(long? id) => MarkOf(_footnotes, id);

    public string? Endnote(long? id) => MarkOf(_endnotes, id);

    public static string MarkOf(int index) => $"[{(index + 1).ToString(CultureInfo.InvariantCulture)}]";

    private string? MarkOf(Dictionary<long, FootnoteEndnoteType> notes, long? id)
    {
        // Each note once, so one that names itself ends
        if (id is null || !notes.Remove(id.Value, out var note)) return null;

        _named.Add(note);
        return MarkOf(_named.Count - 1);
    }

    private static Dictionary<long, FootnoteEndnoteType> ById(OpenXmlElement? notes) =>
        (notes?.Elements<FootnoteEndnoteType>() ?? [])
            .Where(note => note.Id?.Value is not null)
            .DistinctBy(note => note.Id!.Value)
            .ToDictionary(note => note.Id!.Value);
}
