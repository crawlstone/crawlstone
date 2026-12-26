using System.IO.Compression;
using UglyToad.PdfPig.Filters;
using UglyToad.PdfPig.Tokens;
using UglyToad.PdfPig.Util;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Counts what a PdfPig filter makes of a stream, without keeping it, until that is enough.
/// </summary>
public sealed class PdfUnpackedSize(long enough)
{
    // What a single "z" stands for
    private const int ZeroBytes = 4;

    private const int LzwClear = 256;

    private const int LzwEnd = 257;

    private const int FirstLzwEntry = 258;

    // No code is wider than twelve bits, so none names a later entry
    private const int LzwEntries = 4_096;

    public long Of(IFilter filter, Memory<byte> packed, DictionaryToken stream, int index)
    {
        var parameters = DecodeParameterResolver.GetFilterParameters(stream, index);

        return filter switch
        {
            FlateFilter => OfFlate(packed) + LineOf(parameters),
            LzwFilter => OfLzw(packed.Span, parameters) + LineOf(parameters),
            CcittFaxDecodeFilter => OfFax(parameters, stream),
            RunLengthFilter => OfRuns(packed.Span),

            Ascii85Filter => packed.Length + ZeroBytes * (long)packed.Span.Count((byte)'z'),

            // Hexadecimal text only shrinks, the filters of pictures leave a stream as it is
            _ => 0
        };
    }

    // The last line is filled up, so a few bytes become as many as a line is said to have
    private static long LineOf(DictionaryToken parameters)
    {
        if (parameters.GetIntOrDefault(NameToken.Predictor, 1) <= 1) return 0;

        var colors = Math.Min(parameters.GetIntOrDefault(NameToken.Colors, 1), 32);
        var samples = Math.Min((long)parameters.GetIntOrDefault(NameToken.Columns, 1) * colors, int.MaxValue);

        return Math.Max(0, samples * parameters.GetIntOrDefault(NameToken.BitsPerComponent, 8) / 8);
    }

    private long OfFlate(Memory<byte> packed)
    {
        // The two bytes before the packed data say how it was packed
        const int header = 2;
        if (packed.Length <= header) return 0;

        using var data = new MemoryStream(packed[header..].ToArray());
        using var unpacked = new DeflateStream(data, CompressionMode.Decompress);
        var buffer = new byte[81_920];
        var size = 0L;

        try
        {
            while (size <= enough && unpacked.Read(buffer) is > 0 and var read)
            {
                size += read;
            }
        }
        catch (InvalidDataException)
        {
            // PdfPig takes what comes before the damage
        }

        return size;
    }

    // Reads the codes as PdfPig does, but keeps only how long the text of each entry is
    private long OfLzw(ReadOnlySpan<byte> packed, DictionaryToken parameters)
    {
        var late = parameters.GetIntOrDefault(NameToken.EarlyChange, 1) == 1 ? 0 : 1;
        var lengths = new int[LzwEntries];
        var entries = FirstLzwEntry;
        var previous = 0;
        var size = 0L;
        var width = 9;

        lengths.AsSpan(0, LzwClear).Fill(1);

        for (var position = 0L; position + width <= packed.Length * 8L && size <= enough;)
        {
            var code = CodeAt(packed, position, width);
            position += width;
            if (code == LzwEnd) break;

            if (code == LzwClear)
            {
                (entries, previous, width) = (FirstLzwEntry, 0, 9);
                continue;
            }

            var length = code < entries ? lengths[code] : previous + 1;
            if (previous > 0)
            {
                if (entries < LzwEntries) lengths[entries] = previous + 1;
                entries++;
            }

            size += length;
            previous = length;
            width = WidthFor(entries - late);
        }

        return size;
    }

    private static int CodeAt(ReadOnlySpan<byte> packed, long position, int width)
    {
        var index = (int)(position / 8);
        var third = index + 2 < packed.Length ? packed[index + 2] : 0;
        var bits = (packed[index] << 16) | (packed[index + 1] << 8) | third;

        return (bits >> (24 - (int)(position % 8) - width)) & ((1 << width) - 1);
    }

    private static int WidthFor(int entries) =>
        entries switch
        {
            < 511 => 9,
            < 1_023 => 10,
            < 2_047 => 11,
            _ => 12
        };

    private static long OfRuns(ReadOnlySpan<byte> packed)
    {
        const int end = 128;
        var size = 0L;

        for (var index = 0; index < packed.Length && packed[index] != end;)
        {
            var length = packed[index];
            var isRun = length > end;

            size += isRun ? 257 - length : length + 1;
            index += isRun ? 2 : length + 2;
        }

        return size;
    }

    // A picture as large as its dictionary says, whatever the stream holds of it
    private static long OfFax(DictionaryToken parameters, DictionaryToken stream)
    {
        var rows = parameters.GetIntOrDefault(NameToken.Rows);
        var height = stream.GetIntOrDefault(NameToken.Height, NameToken.H);
        var lines = rows > 0 && height > 0 ? height : Math.Max(rows, height);

        return (parameters.GetIntOrDefault(NameToken.Columns, 1_728) + 7L) / 8 * lines;
    }
}
