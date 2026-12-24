using Crawlstone.Engine.Features;

namespace Crawlstone.Features.Playground.Results;

/// <summary>Collects text up to a length and throws an `OutputTooLongException` before it holds more.</summary>
internal sealed class BoundedWriter(int maxLength) : StringWriter
{
    public override void Write(char value)
    {
        Reserve(1);
        base.Write(value);
    }

    public override void Write(string? value)
    {
        Reserve(value?.Length ?? 0);
        base.Write(value);
    }

    public override void Write(char[] buffer, int index, int count)
    {
        Reserve(count);
        base.Write(buffer, index, count);
    }

    public override void Write(ReadOnlySpan<char> buffer)
    {
        Reserve(buffer.Length);
        base.Write(buffer);
    }

    private void Reserve(int count)
    {
        if (GetStringBuilder().Length + count > maxLength) throw new OutputTooLongException();
    }
}
