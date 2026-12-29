using System.IO.Compression;
using System.Text;

namespace Crawlstone.Engine.Tests.Content.Documents.Support;

// The least a Word document is made of, each part of which a test may put otherwise than Word does
public sealed class WordPackage
{
    public const string MainType =
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml";

    public const string RelationshipTypes = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    private const string Package = "http://schemas.openxmlformats.org/package/2006";

    private const string PropertiesDeclaration =
        "<Override PartName=\"/docProps/core.xml\" "
        + "ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/>";

    private const string PropertiesRelationship =
        $"<Relationship Id=\"r2\" Type=\"{Package}/relationships/metadata/core-properties\" "
        + "Target=\"docProps/core.xml\"/>";

    public required string Document { get; init; }

    // Megabytes of spaces at the end of the first paragraph, written as they are packed: as a string they cost gigabytes
    public int Spaces { get; init; }

    // Of the main part, to pictures and other parts
    public string Relationships { get; init; } = "";

    // What the document says about itself, none when null
    public string? Properties { get; init; }

    public string Name { get; init; } = "word/document.xml";

    // How the content types name the main part
    public string Declaration { get; init; } = $"<Override PartName=\"/word/document.xml\" ContentType=\"{MainType}\"/>";

    // A part may lie in the zip in several files, one after the other
    public int Pieces { get; init; } = 1;

    private string CoreProperties =>
        $"<cp:coreProperties xmlns:cp=\"{Package}/metadata/core-properties\" "
        + "xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:dcterms=\"http://purl.org/dc/terms/\" "
        + $"xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">{Properties}</cp:coreProperties>";

    public byte[] Build()
    {
        using var file = new MemoryStream();

        using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
        {
            Add(
                zip,
                "[Content_Types].xml",
                $"<Types xmlns=\"{Package}/content-types\">"
                + "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>"
                + $"{Declaration}{(Properties is null ? "" : PropertiesDeclaration)}</Types>");
            Add(
                zip,
                "_rels/.rels",
                $"<Relationships xmlns=\"{Package}/relationships\"><Relationship Id=\"r1\" "
                + $"Type=\"{RelationshipTypes}/officeDocument\" Target=\"{Name}\"/>"
                + $"{(Properties is null ? "" : PropertiesRelationship)}</Relationships>");
            Add(
                zip,
                "word/_rels/document.xml.rels",
                $"<Relationships xmlns=\"{Package}/relationships\">{Relationships}</Relationships>");
            if (Properties is not null) Add(zip, "docProps/core.xml", CoreProperties);
            AddDocument(zip);
        }

        return file.ToArray();
    }

    private void AddDocument(ZipArchive zip)
    {
        if (Pieces == 1)
        {
            AddWithSpaces(zip);
            return;
        }

        foreach (var (piece, text) in Document.Chunk(Document.Length / Pieces + 1).Index())
        {
            var last = piece == Pieces - 1 ? ".last" : "";
            Add(zip, $"{Name}/[{piece}]{last}.piece", new string(text));
        }
    }

    private void AddWithSpaces(ZipArchive zip)
    {
        var end = Spaces == 0 ? Document.Length : Document.IndexOf("</w:p>", StringComparison.Ordinal);
        var megabyte = Encoding.UTF8.GetBytes(new string(' ', 1024 * 1024));

        using var entry = zip.CreateEntry(Name, CompressionLevel.Fastest).Open();
        entry.Write(Encoding.UTF8.GetBytes(Document[..end]));

        for (var written = 0; written < Spaces; written++)
        {
            entry.Write(megabyte);
        }

        entry.Write(Encoding.UTF8.GetBytes(Document[end..]));
    }

    private static void Add(ZipArchive zip, string name, string content)
    {
        using var entry = zip.CreateEntry(name, CompressionLevel.Fastest).Open();
        entry.Write(Encoding.UTF8.GetBytes(content));
    }
}
