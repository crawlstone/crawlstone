using System.IO.Compression;
using System.Text;

namespace Crawlstone.Engine.Tests.Features.Content.Documents.Support;

// Bytes packed by the filters a PDF names, for streams PdfPig unpacks but never writes
public static class PdfPackings
{
    private const int Clear = 256;

    private const int End = 257;

    private const int FirstOwn = 258;

    private const int LastOwn = 4_093;

    private const int Megabyte = 1024 * 1024;

    public static byte[] Flate(byte[] unpacked)
    {
        using var packed = new MemoryStream();

        using (var zlib = new ZLibStream(packed, CompressionLevel.Fastest))
        {
            zlib.Write(unpacked);
        }

        return packed.ToArray();
    }

    /// <summary>The text as it is, then so many megabytes of spaces in runs of 128.</summary>
    public static byte[] RunLength(string text, int megabytes = 0)
    {
        var literals = Encoding.Latin1
            .GetBytes(text)
            .Chunk(128)
            .SelectMany(chunk => chunk.Prepend((byte)(chunk.Length - 1)));
        var runs = Enumerable
            .Repeat<byte[]>([129, (byte)' '], megabytes * Megabyte / 128)
            .SelectMany(run => run);

        return [.. literals, .. runs, 128];
    }

    /// <summary>Late codes grow one entry later than usual, as `EarlyChange 0` says.</summary>
    public static byte[] Lzw(string text, bool isLate = false) => Packed([Clear, .. CodesOf(text), End], isLate);

    /// <summary>So many megabytes of spaces, each code of which stands for one more than the last.</summary>
    public static byte[] LzwSpaces(int megabytes)
    {
        var longest = LastOwn - FirstOwn + 2;
        var spaces = longest * (longest + 1L) / 2;
        var tables = (int)(megabytes * (long)Megabyte / spaces) + 1;
        var table = Enumerable
            .Range(FirstOwn, LastOwn - FirstOwn + 1)
            .Prepend(' ')
            .Prepend(Clear);

        return Packed([.. Enumerable.Repeat(table, tables).SelectMany(codes => codes), End]);
    }

    /// <summary>Single spaces that never clear the table, which PdfPig lets grow without an end.</summary>
    public static byte[] LzwWithoutClear(int codes) => Packed([.. Enumerable.Repeat((int)' ', codes), End]);

    private static List<int> CodesOf(string text)
    {
        var codes = new List<int>();
        var own = new Dictionary<(int Prefix, char Next), int>();
        int prefix = text[0];

        foreach (var next in text[1..])
        {
            if (own.TryGetValue((prefix, next), out var longer))
            {
                prefix = longer;
                continue;
            }

            codes.Add(prefix);
            own[(prefix, next)] = FirstOwn + own.Count;
            prefix = next;
            if (own.Count < LastOwn - FirstOwn) continue;

            codes.Add(Clear);
            own.Clear();
        }

        codes.Add(prefix);
        return codes;
    }

    // The most significant bit first, and a code as wide as the table of its reader asks for
    private static byte[] Packed(IReadOnlyList<int> codes, bool isLate = false)
    {
        var packed = new List<byte>();
        var (waiting, bits, known, isFirst) = (0, 0, FirstOwn, true);

        foreach (var code in codes)
        {
            var width = (isLate ? known - 1 : known) switch
            {
                < 511 => 9,
                < 1_023 => 10,
                < 2_047 => 11,
                _ => 12
            };

            waiting = (waiting << width) | code;
            bits += width;

            for (; bits >= 8; bits -= 8)
            {
                packed.Add((byte)(waiting >> (bits - 8)));
            }

            known = code == Clear ? FirstOwn : known + (isFirst ? 0 : 1);
            isFirst = code == Clear;
        }

        packed.Add((byte)(waiting << (8 - bits)));
        return [.. packed];
    }
}
