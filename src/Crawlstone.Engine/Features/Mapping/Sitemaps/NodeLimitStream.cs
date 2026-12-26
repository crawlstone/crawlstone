namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

// A reader takes a whole element's attributes or CDATA section before telling, so a huge one is broken off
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

    // The reader has come to the next node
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
