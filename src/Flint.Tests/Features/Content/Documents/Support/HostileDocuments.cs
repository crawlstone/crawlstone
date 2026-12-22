using System.IO.Compression;
using System.Text;

namespace Flint.Tests.Features.Content.Documents.Support;

// Documents made to break, fill or hold up whatever reads them
public static class HostileDocuments
{
    private const string Word =
        "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>{0}</w:body></w:document>";

    private const string Relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    // A color made by a function that is made of itself; reading it overflows the stack
    public static byte[] LoopingFunction() =>
        RawPdf.OnePage(
            "/C cs 0.5 scn " + RawPdf.Text,
            "/ColorSpace << /C [/Separation /X /DeviceRGB 6 0 R] >>",
            "<< /FunctionType 3 /Domain [0 1] /Functions [6 0 R] /Bounds [] /Encode [0 1] >>");

    /// <summary>Drawings that show the next one ten times each, ten million in all.</summary>
    public static byte[] DrawingsWithinDrawings()
    {
        const string form = "/Type /XObject /Subtype /Form /BBox [0 0 1 1] /Resources << /XObject << /X {0} 0 R >> >>";
        var forms = Enumerable
            .Range(6, 8)
            .Select(number => RawPdf.Stream(
                number < 13 ? string.Concat(Enumerable.Repeat("/X Do ", 10)) : "0 0 m 1 1 l S",
                string.Format(form, number + 1)));

        return RawPdf.OnePage("/X Do " + RawPdf.Text, "/XObject << /X 6 0 R >>", [.. forms]);
    }

    public static byte[] NestedArrays() => RawPdf.OnePage(new string('[', 2_000_000) + RawPdf.Text);

    /// <summary>A page whose content is so many megabytes long once it is unpacked.</summary>
    public static byte[] PackedPdf(int megabytes) => RawPdf.OnePageOf(RawPdf.PackedStream(RawPdf.Text, megabytes));

    public static byte[] PackedRuns(int megabytes) =>
        RawPdf.OnePageOf(RawPdf.Stream(PdfPackings.RunLength(RawPdf.Text, megabytes), "/RunLengthDecode"));

    public static byte[] PackedLzw(int megabytes) =>
        RawPdf.OnePageOf(RawPdf.Stream(PdfPackings.LzwSpaces(megabytes), "/LZWDecode"));

    /// <summary>Runs that are packed once more, a hundred thousandth of what they hold.</summary>
    public static byte[] PackedTwice(int megabytes)
    {
        var packed = PdfPackings.Flate(PdfPackings.RunLength(RawPdf.Text, megabytes));
        return RawPdf.OnePageOf(RawPdf.Stream(packed, "/FlateDecode /RunLengthDecode"));
    }

    // One line of the page is as long as its parameters say, however little of it is there
    public static byte[] LongLine(string filter, string parameters) =>
        RawPdf.OnePageOf(
            RawPdf.Stream(
                filter == "/FlateDecode" ? PdfPackings.Flate([0, 0]) : [0, 0, 0, 0],
                filter,
                $"/DecodeParms [<< {parameters} >>]"));

    /// <summary>A picture with a text, whose font PdfPig leaves out as soon as anything is wrong with it.</summary>
    public static byte[] PictureWithFont(byte[] encoding, string filters) =>
        RawPdf.WithFont(
            "<< /Type /Font /Subtype /Type0 /BaseFont /X /Encoding 6 0 R /DescendantFonts [7 0 R] >>",
            "BI /W 1 /H 1 /BPC 8 /CS /G ID x EI " + RawPdf.Text,
            RawPdf.Stream(encoding, filters));

    /// <summary>A Word document whose text is so many megabytes long once it is unpacked.</summary>
    public static byte[] PackedWord(int megabytes) =>
        WordOf(string.Format(Word, $"<w:p>{new string(' ', megabytes * 1024 * 1024)}</w:p>"));

    public static byte[] NestedWord(int depth)
    {
        var start = string.Concat(Enumerable.Repeat("<w:sdt><w:sdtContent>", depth));
        var end = string.Concat(Enumerable.Repeat("</w:sdtContent></w:sdt>", depth));

        return WordOf(string.Format(Word, start + end));
    }

    // Each entity is ten of the one before it, a billion in all
    public static byte[] ExpandingWord()
    {
        var entities = Enumerable
            .Range(1, 9)
            .Select(number => $"<!ENTITY e{number} \"{string.Concat(Enumerable.Repeat($"&e{number - 1};", 10))}\">");
        var type = $"<!DOCTYPE w:document [<!ENTITY e0 \"pump\">{string.Concat(entities)}]>";

        return WordOf(type + string.Format(Word, "<w:p><w:r><w:t>&e9;</w:t></w:r></w:p>"));
    }

    /// <summary>A document whose template, picture and text of another file stand at an address.</summary>
    public static byte[] WordThatNames(string address)
    {
        var parts = new[] { "image", "attachedTemplate", "aFChunk", "subDocument" }
            .Select((type, index) =>
                $"<Relationship Id=\"r{index}\" Type=\"{Relationships}/{type}\" Target=\"{address}\" TargetMode=\"External\"/>");

        return WordOf(
            string.Format(Word, "<w:p><w:r><w:t>Hello pump world</w:t></w:r></w:p>"),
            string.Concat(parts));
    }

    private static byte[] WordOf(string document, string relationships = "")
    {
        const string package = "http://schemas.openxmlformats.org/package/2006";
        using var file = new MemoryStream();

        using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
        {
            Add(
                "[Content_Types].xml",
                $"<Types xmlns=\"{package}/content-types\">"
                + "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>"
                + "<Override PartName=\"/word/document.xml\" ContentType="
                + "\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/></Types>");
            Add(
                "_rels/.rels",
                $"<Relationships xmlns=\"{package}/relationships\"><Relationship Id=\"r1\" "
                + $"Type=\"{Relationships}/officeDocument\" Target=\"word/document.xml\"/></Relationships>");
            Add(
                "word/_rels/document.xml.rels",
                $"<Relationships xmlns=\"{package}/relationships\">{relationships}</Relationships>");
            Add("word/document.xml", document);

            void Add(string name, string content)
            {
                using var entry = zip.CreateEntry(name, CompressionLevel.Fastest).Open();
                entry.Write(Encoding.UTF8.GetBytes(content));
            }
        }

        return file.ToArray();
    }
}
