namespace Flint.Features.Content;

// Drops what goes past its limit, so a part that turns out too long never takes the memory for all of it
public sealed class LimitedWriter(int maxCharacters) : StringWriter
{
    private long _written;

    public bool IsOver => _written > maxCharacters;

    public override void Write(char value) => Write([value]);

    public override void Write(string? value) => Write(value.AsSpan());

    public override void Write(char[] buffer, int index, int count) => Write(buffer.AsSpan(index, count));

    public override void Write(ReadOnlySpan<char> buffer)
    {
        _written += buffer.Length;
        if (!IsOver) GetStringBuilder().Append(buffer);
    }
}
