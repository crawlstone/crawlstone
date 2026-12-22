namespace Flint.Features.Fetching.Judging;

/// <summary>
/// Follows what a page has of its own while the scanner goes through it: the text and the elements of its `main`, and
/// the running text beside menus, header and footer.
/// </summary>
internal sealed class MainPart(bool isExpected)
{
    // With more a sentence is no placeholder
    private const int MostOfPlaceholder = 100;

    private static readonly HashSet<string> Menus = new(["nav", "dialog"], StringComparer.Ordinal);

    private static readonly HashSet<string> Frames =
        new(["nav", "dialog", "header", "footer", "aside", "a", "button"], StringComparer.Ordinal);

    // What one can read, follow or fill in
    private static readonly HashSet<string> Offers =
        new(
            [
                "h1", "h2", "h3", "h4", "h5", "h6", "a", "button", "input", "select", "textarea", "table",
                "img", "picture", "video", "canvas", "iframe", "embed", "object"
            ],
            StringComparer.Ordinal);

    // Of each element with a part to play, how many are open
    private readonly Dictionary<string, int> _open = new(StringComparer.Ordinal);

    private int _text;

    private bool _isSeen;

    private bool _hasOffer;

    private bool IsInMain => _open.GetValueOrDefault("main") > 0;

    /// <summary>Whether the rest of the page can change nothing about it.</summary>
    public bool IsDecided => !isExpected || _hasOffer || _text >= MostOfPlaceholder;

    /// <summary>Whether the main part is there and holds a mere sentence, if anything.</summary>
    public bool IsPlaceholder => _isSeen && !IsDecided;

    /// <summary>Goes into an element; a picture that is part of the page itself only holds a place.</summary>
    public void Enter(string name, bool isPlace)
    {
        if (name == "main") _isSeen = true;
        if (IsInMain && !IsInside(Menus) && Offers.Contains(name) && !isPlace) _hasOffer = true;
        if (name == "main" || Frames.Contains(name)) _open[name] = _open.GetValueOrDefault(name) + 1;
    }

    public void Leave(string name)
    {
        if (_open.GetValueOrDefault(name) > 0) _open[name]--;
    }

    public void Count(int characters)
    {
        if (!IsInside(IsInMain ? Menus : Frames)) _text += characters;
    }

    private bool IsInside(HashSet<string> names) =>
        _open.Any(element => element.Value > 0 && names.Contains(element.Key));
}
