using System.Globalization;
using Crawlstone.Engine.Content.Documents.Office;
using Crawlstone.Engine.Content.Results;
using DocumentFormat.OpenXml.Packaging;

namespace Crawlstone.Engine.Content.Documents.Word;

/// <summary>
/// Reads a Word document.
/// Nothing it names outside of itself is ever fetched.
/// </summary>
public static class WordParser
{
    public static ParsedDocument Parse(Stream body)
    {
        using var package = OfficePackage.Open(body);
        using var document = WordprocessingDocument.Open(package, OfficePackage.Settings);
        var main = document.MainDocumentPart;
        if (main?.Document?.Body is not { } content) throw OfficePackage.WithoutText();

        var html = new DocumentHtml();
        new WordWriter(main, html).Write(content);

        return new ParsedDocument(html.ToString(), MetadataOf(document, main), []);
    }

    private static PageMetadata MetadataOf(WordprocessingDocument document, MainDocumentPart main)
    {
        var known = OfficePackage.MetadataOf(document);
        var language = main.StyleDefinitionsPart?.Styles?.DocDefaults
            ?.RunPropertiesDefault?.RunPropertiesBaseStyle?.Languages?.Val?.Value;
        var pages = document.ExtendedFilePropertiesPart?.Properties?.Pages?.Text;

        return known with
        {
            Language = known.Language ?? language,
            PageCount = int.TryParse(pages, CultureInfo.InvariantCulture, out var count) ? count : null
        };
    }
}
