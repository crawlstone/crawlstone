using System.Globalization;
using System.IO.Compression;
using System.Xml;
using DocumentFormat.OpenXml.Packaging;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Content.Documents.Word;

/// <summary>Reads a Word document. Nothing it names outside of itself is ever fetched.</summary>
public static class WordParser
{
    // The parts of a document, its images included, once they are unpacked
    private const long MaxUnpackedBytes = 200L * 1024 * 1024;

    // Characters of one part; a page of text with its formatting takes 10,000
    private const long MaxPartCharacters = 60_000_000;

    // Ten tables within each other take 40; the SDK calls itself for each level
    private const int MaxDepth = 1_000;

    public static ParsedDocument Parse(Stream body)
    {
        CheckParts(body);

        var settings = new OpenSettings
        {
            MaxCharactersInPart = MaxPartCharacters
        };

        using var document = WordprocessingDocument.Open(body, isEditable: false, settings);
        var main = document.MainDocumentPart;
        if (main?.Document?.Body is not { } content) throw Failed(ErrorCode.Unprocessable, "The document has no text.");

        var html = new DocumentHtml();
        new WordWriter(main, html).Write(content);

        return new ParsedDocument(html.ToString(), MetadataOf(document, main), []);
    }

    private static void CheckParts(Stream body)
    {
        using var zip = new ZipArchive(body, ZipArchiveMode.Read, leaveOpen: true);
        var isLong = zip.Entries.Any(entry => IsXml(entry) && entry.Length > MaxPartCharacters);
        if (isLong || zip.Entries.Sum(entry => entry.Length) > MaxUnpackedBytes)
            throw Failed(ErrorCode.TooLarge, "The document is too large once it is unpacked.");

        foreach (var entry in zip.Entries.Where(IsXml))
        {
            CheckDepth(entry);
        }

        body.Position = 0;
    }

    private static void CheckDepth(ZipArchiveEntry entry)
    {
        using var part = entry.Open();
        using var xml = XmlReader.Create(part);

        while (xml.Read())
        {
            if (xml.Depth > MaxDepth) throw Failed(ErrorCode.Unprocessable, "The document is nested too deeply.");
        }
    }

    private static bool IsXml(ZipArchiveEntry entry) => entry.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase);

    private static PageMetadata MetadataOf(WordprocessingDocument document, MainDocumentPart main)
    {
        var properties = document.PackageProperties;
        var language = main.StyleDefinitionsPart?.Styles?.DocDefaults
            ?.RunPropertiesDefault?.RunPropertiesBaseStyle?.Languages?.Val?.Value;
        var pages = document.ExtendedFilePropertiesPart?.Properties?.Pages?.Text;

        return new PageMetadata
        {
            Title = properties.Title,
            Author = properties.Creator,
            Description = properties.Description ?? properties.Subject,
            Keywords = properties.Keywords,
            Language = properties.Language ?? language,
            CreatedAt = Iso(properties.Created),
            ModifiedAt = Iso(properties.Modified),
            PageCount = int.TryParse(pages, CultureInfo.InvariantCulture, out var count) ? count : null
        };
    }

    private static string? Iso(DateTime? time) =>
        time?.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    private static FlintException Failed(ErrorCode code, string message) => new(new FlintError(code, message));
}
