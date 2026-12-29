using System.Text.RegularExpressions;
using AngleSharp.Css;
using AngleSharp.Css.Dom;

namespace Crawlstone.Engine.Content.Cleanup;

// Whether one compound selector stays cheap on a deep page, asked of what AngleSharp read: escapes hide much in a text
internal sealed partial class SelectorBounds : ISelectorVisitor
{
    private const string Namespace = "|";

    private static readonly char[] Combinators = [' ', '>', '~', '+'];

    private bool _isWithin = true;

    public static bool Holds(ISelector compound)
    {
        var bounds = new SelectorBounds();
        compound.Accept(bounds);

        return bounds._isWithin;
    }

    public void Many(IEnumerable<ISelector> selectors)
    {
        foreach (var selector in selectors)
        {
            selector.Accept(this);
        }
    }

    // The steps are Crawlstone's own; only a namespace belongs to a single one
    public void Combinator(IEnumerable<ISelector> selectors, IEnumerable<string> symbols)
    {
        _isWithin &= symbols.All(symbol => symbol == Namespace);
        Many(selectors);
    }

    public void List(IEnumerable<ISelector> selectors) => _isWithin = false;

    // Tried on every neighbour, so nothing in it may look through the neighbours or the text again
    public void Child(string name, int step, int offset, ISelector selector) =>
        _isWithin &= IsPlain(selector.Text) && !Search().IsMatch(selector.Text);

    // An argument comes as text only
    public void PseudoClass(string name)
    {
        var open = name.IndexOf('(');
        if (open < 0) return;

        _isWithin &= name[..open] switch
        {
            "has" or "host" or "host-context" => false,
            "not" or "is" or "where" or "matches" => IsPlain(name[(open + 1)..^1]),
            _ => true
        };
    }

    public void Attribute(string name, string op, string? value)
    {
    }

    public void Type(string name)
    {
    }

    public void Id(string value)
    {
    }

    public void Class(string name)
    {
    }

    public void PseudoElement(string name)
    {
    }

    private static bool IsPlain(string argument)
    {
        // The space of a list and the plus of `2n+1` combine nothing
        var text = Position().Replace(argument.Replace(", ", ","), "");

        return text.IndexOfAny(Combinators) < 0 && !Walk().IsMatch(text);
    }

    [GeneratedRegex(@"(?<=(child|type|column)\()-?\d+n([+-]\d+)?(?=\))")]
    private static partial Regex Position();

    [GeneratedRegex(@":has\(|:host|\|\|")]
    private static partial Regex Walk();

    [GeneratedRegex(@"-of-type|column\(|contains\(")]
    private static partial Regex Search();
}
