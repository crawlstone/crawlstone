using System.Text;

namespace Crawlstone.Engine.Features.Fetching.Gateway;

/// <summary>Reads the head of an HTTP/1.1 message and keeps what came after it.</summary>
internal sealed class HeadReader(Stream stream)
{
    private const int LongestHead = 32 * 1024;

    private readonly byte[] _buffer = new byte[LongestHead];

    private int _start;

    private int _end;

    /// <summary>What was read behind the last head, which belongs to the body or the tunnel.</summary>
    public ReadOnlyMemory<byte> Rest => _buffer.AsMemory(_start, _end - _start);

    /// <summary>Whether the other side closed before a head was whole.</summary>
    public bool HasEnded { get; private set; }

    /// <summary>The next head with its empty line; null when the other side closed or sent one too long.</summary>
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
        var end = _buffer.AsSpan(0, _end).IndexOf("\r\n\r\n"u8);

        return end < 0
            ? 0
            : end + 4;
    }

    private string Take(int length)
    {
        _start = length;

        return Encoding.Latin1.GetString(_buffer, 0, length);
    }
}
