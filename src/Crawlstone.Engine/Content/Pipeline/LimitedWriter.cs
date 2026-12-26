namespace Crawlstone.Engine.Content.Pipeline;

/// <summary>
/// A writer that drops what goes past its limit.
/// </summary>
public sealed class LimitedWriter(int maxCharacters) : StringWriter
{
    /// <summary>
    /// What was written in all, also when it was dropped.
    /// </summary>
    public long Length { get; private set; }

    public override void Write(char value) => Write([value]);

    public override void Write(string? value) => Write(value.AsSpan());

    public override void Write(char[] buffer, int index, int count) => Write(buffer.AsSpan(index, count));

    public override void Write(ReadOnlySpan<char> buffer)
    {
        Length += buffer.Length;
        // A part that turns out too long never takes the memory for all of it
        if (Length <= maxCharacters) GetStringBuilder().Append(buffer);
    }
}
