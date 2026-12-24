namespace Crawlstone.Engine.Features.Fetching.Judging;

/// <summary>Counts the text inside elements with the `hidden` attribute, while the scanner goes through them.</summary>
internal sealed class HiddenText
{
    // They have no end tag, so nothing is inside them
    private static readonly HashSet<string> VoidElements =
        new(
            ["area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "source", "track", "wbr"],
            StringComparer.Ordinal);

    private string? _element;

    // How many of its name are open, itself included
    private int _depth;

    private int _start;

    private int _length;

    private int _longest;

    public bool IsOpen => _element is not null;

    /// <summary>Goes into an element, where so many characters came before it.</summary>
    public void Enter(string name, bool isHidden, int characters)
    {
        if (name == _element) _depth++;
        if (IsOpen || !isHidden || VoidElements.Contains(name)) return;

        (_element, _depth, _start) = (name, 1, characters);
    }

    public void Leave(string name, int characters)
    {
        if (name != _element || --_depth > 0) return;

        _length = LengthAt(characters);
        _longest = Math.Max(_longest, characters - _start);
        _element = null;
    }

    /// <summary>How many of the characters so far are hidden.</summary>
    public int LengthAt(int characters) =>
        IsOpen
            ? _length + characters - _start
            : _length;

    /// <summary>
    /// How many of all characters count as shown. A hidden part that is most of the page does, as it does for the
    /// content: a script shows it later.
    /// </summary>
    public int ShownOf(int characters)
    {
        var longest = IsOpen
            ? Math.Max(_longest, characters - _start)
            : _longest;

        var shown = characters - LengthAt(characters);

        return longest > characters / 2
            ? shown + longest
            : shown;
    }
}
