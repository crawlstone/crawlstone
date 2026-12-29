using System.Globalization;
using System.IO.Compression;
using System.IO.Packaging;
using System.Xml;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using DocumentFormat.OpenXml.Packaging;

namespace Crawlstone.Engine.Content.Documents.Office;

/// <summary>
/// Checks that each part of a file of Word, Excel or PowerPoint is safe to read, and reads what it says about itself.
/// </summary>
public static class OfficePackage
{
    // The parts of a document, its images included, once they are unpacked
    private const long MaxUnpackedBytes = 200L * 1024 * 1024;

    // Characters of one part; a page of text with its formatting takes 10,000
    private const long MaxPartCharacters = 60_000_000;

    // Ten tables within each other take 40; the SDK calls itself for each level
    private const int MaxDepth = 1_000;

    public static OpenSettings Settings =>
        new()
        {
            MaxCharactersInPart = MaxPartCharacters
        };

    public static void Check(Stream body)
    {
        CheckSize(body);

        using var package = Package.Open(body, FileMode.Open, FileAccess.Read);
        foreach (var part in package.GetParts())
        {
            CheckPart(part);
        }
    }

    // Other programs write a date or a language Office would not; the text is worth more than what is said about it
    public static PageMetadata MetadataOf(OpenXmlPackage document)
    {
        try
        {
            return ReadMetadata(document);
        }
        catch (Exception exception) when (exception is XmlException or InvalidDataException or ArgumentException)
        {
            return new PageMetadata();
        }
    }

    public static CrawlstoneException WithoutText() => Failed(ErrorCode.Unprocessable, "The document has no text.");

    private static PageMetadata ReadMetadata(OpenXmlPackage document)
    {
        var properties = document.PackageProperties;

        return new PageMetadata
        {
            Title = properties.Title,
            Author = properties.Creator,
            Description = properties.Description ?? properties.Subject,
            Keywords = properties.Keywords,
            Language = properties.Language,
            CreatedAt = Iso(properties.Created),
            ModifiedAt = Iso(properties.Modified)
        };
    }

    private static void CheckSize(Stream body)
    {
        using var zip = new ZipArchive(body, ZipArchiveMode.Read, leaveOpen: true);
        if (zip.Entries.Sum(entry => entry.Length) > MaxUnpackedBytes) throw TooLarge();

        body.Position = 0;
    }

    // Neither the name nor the type of a part tells: the SDK reads the document itself whatever type it is given
    private static void CheckPart(PackagePart part)
    {
        try
        {
            using var stream = part.GetStream(FileMode.Open, FileAccess.Read);
            using var xml = XmlReader.Create(stream);
            var isLong = stream.Length > MaxPartCharacters;

            while (xml.Read())
            {
                if (isLong) throw TooLarge();
                if (xml.Depth > MaxDepth) throw Failed(ErrorCode.Unprocessable, "The document is nested too deeply.");
            }
        }
        catch (Exception exception) when (exception is XmlException or InvalidDataException)
        {
            // A picture or the like, or damage that ends the reader of the SDK at the same place
        }
    }

    private static string? Iso(DateTime? time) =>
        time?.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    private static CrawlstoneException TooLarge() =>
        Failed(ErrorCode.TooLarge, "The document is too large once it is unpacked.");

    private static CrawlstoneException Failed(ErrorCode code, string message) =>
        new(new CrawlstoneError(code, message));
}
