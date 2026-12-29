namespace Crawlstone.Engine.Content.Markdown;

/// <summary>
/// Tells line by line whether a fenced code block is open, whose content is left as it is.
/// </summary>
public sealed class MarkdownFences
{
    private string? _open;

    public bool IsOpen => _open is not null;

    /// <summary>
    /// Takes the next line; true when it belongs to a code block, its fences included.
    /// </summary>
    public bool Take(string line)
    {
        var text = line.AsSpan().TrimStart(" >");
        var fence = FenceOf(text);

        if (_open is null)
        {
            _open = fence;
            return fence is not null;
        }

        if (Closes(fence, text)) _open = null;

        return true;
    }

    private bool Closes(string? fence, ReadOnlySpan<char> text) =>
        fence is not null
        && fence.StartsWith(_open!, StringComparison.Ordinal)
        && text.TrimEnd().Length == fence.Length;

    private static string? FenceOf(ReadOnlySpan<char> text)
    {
        if (text.Length < 3 || text[0] is not ('`' or '~')) return null;

        var end = text.IndexOfAnyExcept(text[0]);
        var length = end < 0 ? text.Length : end;

        // `` ```a``b``` text `` is code in a line, since no language holds a backtick
        return length >= 3 && (text[0] == '~' || !text[length..].Contains('`'))
            ? text[..length].ToString()
            : null;
    }
}
