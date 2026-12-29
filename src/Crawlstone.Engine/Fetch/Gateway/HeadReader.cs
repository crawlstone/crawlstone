using System.Text;

namespace Crawlstone.Engine.Fetch.Gateway;

// Reads the head of an HTTP/1.1 message and keeps what came after it
internal sealed class HeadReader(Stream stream)
{
    private const int LongestHead = 32 * 1024;

    private readonly byte[] _buffer = new byte[LongestHead];

    private int _start;

    private int _end;

    // Set for a site, whose lines may end without the carriage return, as every browser allows
    public bool TakesBareLines { get; init; }

    // What was read behind the last head, which belongs to the body or the tunnel
    public ReadOnlyMemory<byte> Rest => _buffer.AsMemory(_start, _end - _start);

    // Whether the other side closed before a head was whole
    public bool HasEnded { get; private set; }

    // The next head with its empty line; null when the other side closed or sent one too long
    public async Task<string?> ReadAsync(CancellationToken cancellationToken)
    {
        MoveToFront();

        while (true)
        {
            var length = LengthOfHead();
            if (length > 0) return Take(length);
            if (_end == _buffer.Length) return null;

            var count = await stream.ReadAsync(_buffer.AsMemory(_end), cancellationToken);
            HasEnded = count == 0;
            if (HasEnded) return null;

            _end += count;
        }
    }

    private void MoveToFront()
    {
        Rest.CopyTo(_buffer);
        _end -= _start;
        _start = 0;
    }

    private int LengthOfHead()
    {
        var read = _buffer.AsSpan(0, _end);
        var length = EndOf(read, "\r\n\r\n"u8);
        if (!TakesBareLines) return length;

        int[] ends = [length, EndOf(read, "\n\n"u8), EndOf(read, "\n\r\n"u8)];

        return ends
            .Where(end => end > 0)
            .DefaultIfEmpty()
            .Min();
    }

    private static int EndOf(ReadOnlySpan<byte> read, ReadOnlySpan<byte> emptyLine)
    {
        var start = read.IndexOf(emptyLine);

        return start < 0
            ? 0
            : start + emptyLine.Length;
    }

    private string Take(int length)
    {
        _start = length;

        return Encoding.Latin1.GetString(_buffer, 0, length);
    }
}
