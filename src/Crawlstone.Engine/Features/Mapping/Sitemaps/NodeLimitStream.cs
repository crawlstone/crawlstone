namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

/// <summary>
/// Breaks off a file whose reader takes too much at once: it holds every attribute of an element, or a whole CDATA
/// section, before it tells of the first one.
/// </summary>
internal sealed class NodeLimitStream(Stream content) : Stream
{
    // An article with its pictures in it, as some feeds have
    private const int MostBytes = 1_000_000;

    private int _taken;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>The reader has come to the next node.</summary>
    public void StartNode() => _taken = 0;

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        if (_taken > MostBytes) throw new InvalidDataException("One node of the file is too large.");

        var length = content.Read(buffer);
        _taken += length;

        return length;
    }

    public override void Flush()
    {
    }

    public override void SetLength(long value) => throw new NotSupportedException();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
