using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Crawlstone.Engine.Tests.Content.Documents.Support;

// Documents no writer makes, put together from their objects; the first one is the catalog
public static class RawPdf
{
    public const string Text = "BT /F1 12 Tf 72 700 Td (Hello pump world) Tj ET";

    private const string Catalog = "<< /Type /Catalog /Pages 2 0 R >>";

    private const string Page =
        "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> ";

    private const string Font = "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>";

    // One page, whose resources and further objects from the number 6 on are the caller's
    public static byte[] OnePage(string content, string resources = "", params string[] more) =>
        Of(
            "",
            [Catalog, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>", $"{Page}{resources} >> >>", Stream(content), Font, .. more]);

    // One page with this font in place of Helvetica
    public static byte[] WithFont(string font, string content, params string[] more) =>
        Of(
            "",
            [Catalog, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>", $"{Page} >> >>", Stream(content), font, .. more]);

    // One page with this annotation
    public static byte[] WithAnnotation(string annotation) =>
        Of(
            "",
            Catalog,
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            $"{Page} >> /Annots [{annotation}] >>",
            Stream(Text),
            Font);

    public static byte[] ManyPages(int count)
    {
        var kids = Enumerable
            .Range(6, count)
            .Select(number => $"{number} 0 R");
        var pages = Enumerable.Repeat($"{Page} >> >>", count);

        return Of(
            "",
            [Catalog, $"<< /Type /Pages /Kids [{string.Join(' ', kids)}] /Count {count} >>", "null", Stream(Text), Font, .. pages]);
    }

    // A page for each of the contents
    public static byte[] Pages(params string[] contents)
    {
        var kids = contents.Select((_, index) => $"{6 + 2 * index} 0 R");
        var pages = contents.SelectMany((content, index) => new[]
        {
            $"{Page.Replace("/Contents 4", $"/Contents {7 + 2 * index}")} >> >>",
            Stream(content)
        });

        return Of(
            "",
            [
                Catalog, $"<< /Type /Pages /Kids [{string.Join(' ', kids)}] /Count {contents.Length} >>",
                "null", "null", Font, .. pages
            ]);
    }

    // Nodes of the page tree, each of which holds the next and the last the first
    public static byte[] LoopingPageTree(int nodes)
    {
        var tree = Enumerable
            .Range(0, nodes)
            .Select(node => $"<< /Type /Pages /Count 1 /Kids [{2 + (node + 1) % nodes} 0 R] >>");

        return Of("", [Catalog, .. tree]);
    }

    public static byte[] Encrypted()
    {
        var key = string.Concat(Enumerable.Repeat("5a", 32));
        var id = string.Concat(Enumerable.Repeat("11", 16));
        var trailer = $"/Encrypt 6 0 R /ID [<{id}> <{id}>]";
        var encryption = $"<< /Filter /Standard /V 1 /R 2 /Length 40 /P -4 /O <{key}> /U <{key}> >>";

        return Of(
            trailer,
            Catalog, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>", $"{Page} >> >>", Stream(Text), Font, encryption);
    }

    public static string Stream(string content, string entries = "") =>
        $"<< /Length {content.Length} {entries} >>\nstream\n{content}\nendstream";

    public static string Stream(byte[] packed, string filters, string entries = "") =>
        Stream(Encoding.Latin1.GetString(packed), $"/Filter [{filters}] {entries}");

    // A stream of so many megabytes of spaces, a thousandth of it once it is packed
    public static string PackedStream(string content, int megabytes, string entries = "")
    {
        using var packed = new MemoryStream();

        using (var zlib = new ZLibStream(packed, CompressionLevel.Fastest))
        {
            zlib.Write(Encoding.Latin1.GetBytes(content));
            var spaces = Encoding.Latin1.GetBytes(new string(' ', 1024 * 1024));

            for (var written = 0; written < megabytes; written++)
            {
                zlib.Write(spaces);
            }
        }

        return Stream(Encoding.Latin1.GetString(packed.ToArray()), $"/Filter /FlateDecode {entries}");
    }

    public static byte[] OnePageOf(string stream) =>
        Of("", Catalog, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>", $"{Page} >> >>", stream, Font);

    private static byte[] Of(string trailer, params string[] objects)
    {
        var file = new StringBuilder("%PDF-1.7\n");
        var offsets = new List<int>();

        for (var index = 0; index < objects.Length; index++)
        {
            offsets.Add(file.Length);
            file.Append(CultureInfo.InvariantCulture, $"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }

        var start = file.Length;
        file.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");

        foreach (var offset in offsets)
        {
            file.Append(CultureInfo.InvariantCulture, $"{offset:D10} 00000 n \n");
        }

        file.Append(
            CultureInfo.InvariantCulture,
            $"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R {trailer} >>\nstartxref\n{start}\n%%EOF\n");

        return Encoding.Latin1.GetBytes(file.ToString());
    }
}
