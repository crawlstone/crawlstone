namespace Crawlstone.Engine.Features.Fetching.Judging;

/// <summary>
/// Follows what a page has of its own while the scanner goes through it: the text and the elements of its `main`, and
/// the running text beside menus, header and footer. Without a `main` the elements beside them count.
/// </summary>
internal sealed class MainPart(bool hasMain)
{
    // With more a sentence is no placeholder
    private const int MostOfPlaceholder = 100;

    // A page without a `main` and with less than this is short, not framed
    private const int LeastFrame = 200;

    private static readonly HashSet<string> Links = new(["a", "button"], StringComparer.Ordinal);

    private static readonly HashSet<string> Menus = new(["nav", "dialog"], StringComparer.Ordinal);

    private static readonly HashSet<string> Frames =
        new(["nav", "dialog", "header", "footer", "aside"], StringComparer.Ordinal);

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

    private bool _hasOffer;

    private bool IsInMain => _open.GetValueOrDefault("main") > 0;

    /// <summary>Whether the rest of the page can change nothing about it.</summary>
    public bool IsDecided => _hasOffer || _text >= MostOfPlaceholder;

    /// <summary>Whether the page has a frame, and of its own a mere sentence, if anything.</summary>
    public bool IsPlaceholder(int characters) => !IsDecided && (hasMain || characters >= LeastFrame);

    /// <summary>Goes into an element; a picture that is part of the page itself only holds a place.</summary>
    public void Enter(string name, bool isPlace)
    {
        if (!isPlace && IsOffer(name)) _hasOffer = true;
        if (name != "main" && !Frames.Contains(name) && !Links.Contains(name)) return;

        _open[name] = _open.GetValueOrDefault(name) + 1;
    }

    // Links beside the main part are a menu, whatever holds them
    private bool IsOffer(string name) =>
        Offers.Contains(name)
        && (IsInMain ? !IsInside(Menus) : !hasMain && !IsInside(Frames) && !Links.Contains(name));

    public void Leave(string name)
    {
        if (_open.GetValueOrDefault(name) > 0) _open[name]--;
    }

    public void Count(int characters)
    {
        var isFrame = IsInMain
            ? IsInside(Menus)
            : IsInside(Frames) || IsInside(Links);

        if (!isFrame) _text += characters;
    }

    private bool IsInside(HashSet<string> names) =>
        _open.Any(element => element.Value > 0 && names.Contains(element.Key));
}
