using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.MainContent;

// Headers, menus, sidebars and banners, unless one of them holds most of the text
public sealed class Boilerplate
{
    private const double MostlyLinks = 0.5;

    // Every ingredient of a recipe can be a link, with its amount beside it
    private const double OnlyLinks = 0.75;

    // Beside this much text a list of links is no content, however long it is
    private const int Article = 500;

    private const int LongestHeading = 200;

    // Words of an id that names a kind of block
    private const int LongestName = 3;

    private static readonly string[] Tags = ["footer", "nav", "dialog"];

    private static readonly string[] Roles =
        ["contentinfo", "navigation", "dialog", "alertdialog", "search"];

    private static readonly HashSet<string> Tokens = new(StringComparer.OrdinalIgnoreCase)
    {
        "menu", "breadcrumb", "breadcrumbs", "cookie", "cookies", "consent", "newsletter", "share",
        "sharing", "social", "related", "comments", "advert", "advertisement", "ads", "modal"
    };

    // Names that menus share with much else
    private static readonly HashSet<string> LinkTokens =
        new(["dropdown", "switcher"], StringComparer.OrdinalIgnoreCase);

    // What buyers say of a product is part of its page, under whatever name
    private static readonly HashSet<string> Reviews = new(["review", "reviews"], StringComparer.OrdinalIgnoreCase);

    // Whole names only: `card-header` heads a card, not the page
    private static readonly HashSet<string> Names =
        new(["footer", "navbar", "navigation"], StringComparer.OrdinalIgnoreCase);

    private static readonly string[] Headings = ["h1", "h2", "h3", "h4", "h5", "h6"];

    // A heading, a row or a term is named after what it says, or is a table's or a list's own header
    private static readonly string[] Texts = [.. Headings, "tr", "th", "thead", "tfoot", "dt", "dd"];

    // `<a class="product-modal">` in a sentence is a word of it
    private static readonly string[] Inline = ["a", "span", "b", "strong", "i", "em", "small", "code", "abbr"];

    private readonly TextSizes _sizes;

    private readonly LinkedText _links;

    private readonly Descendants _headings;

    private readonly Descendants _titles;

    private readonly IReadOnlySet<IElement> _inHeadings;

    private readonly IReadOnlySet<IElement> _inContent;

    private readonly CancellationToken _cancellationToken;

    private readonly HashSet<IElement> _found;

    private Boilerplate(IElement root, TextSizes sizes, CancellationToken cancellationToken)
    {
        var elements = root.Elements(cancellationToken);
        _sizes = sizes;
        _cancellationToken = cancellationToken;
        _links = new LinkedText(elements, sizes);
        _headings = Descendants.Of(elements.Where(element => Headings.Contains(element.LocalName)));
        _titles = Descendants.Of(elements.Where(element => element.LocalName == "h1"));
        _inHeadings = elements.Within(Headings);
        _inContent = InContent(root, elements);
        _found = [.. elements.Where(IsBoilerplate)];
    }

    /// <summary>The sizes are those of the root.</summary>
    public static Boilerplate In(IElement root, TextSizes sizes, CancellationToken cancellationToken) =>
        new(root, sizes, cancellationToken);

    public static void Strip(IElement root, CancellationToken cancellationToken)
    {
        var elements = root.Elements(cancellationToken);
        var sizes = TextSizes.Of(root, cancellationToken);
        var boilerplate = In(root, sizes, cancellationToken);

        foreach (var element in elements.Where(element => boilerplate.Goes(element, sizes[root])))
        {
            element.Remove();
        }
    }

    /// <summary>Whether the element is left out of a part with this much text.</summary>
    public bool Goes(IElement element, int whole) =>
        _found.Contains(element)
        && (_sizes[element] <= whole / 2 || IsLongMenu(element, whole));

    // The menu of a large manual is longer than most of its pages
    private bool IsLongMenu(IElement element, int whole) =>
        whole - _sizes[element] >= Article && _links.ShareOf(element) >= OnlyLinks;

    private bool IsBoilerplate(IElement element)
    {
        if (Texts.Contains(element.LocalName) || _inHeadings.Contains(element) || IsInText(element)) return false;
        if (IsAlways(element)) return true;

        // What heads or accompanies an article belongs to it: its title and date, its ingredients, a quote
        if (IsHeader(element)) return !_inContent.Contains(element) || IsHeadOfNothing(element);
        if (IsSidebar(element)) return !_inContent.Contains(element) || _links.ShareOf(element) >= MostlyLinks;
        if (IsAside(element)) return !_inContent.Contains(element) || _links.ShareOf(element) >= OnlyLinks;

        return _links.ShareOf(element) >= MostlyLinks
            ? HasToken(element.Id) || WordsOf(element.Id).Any(LinkTokens.Contains) || HasLinkToken(element)
            : HasToken(element.Id) && !IsAnchor(element.Id!) && !IsNamedAfterItsHeading(element);
    }

    private bool IsHeadOfNothing(IElement header) =>
        _titles.FirstIn(header) is null && _links.ShareOf(header) >= MostlyLinks;

    private bool IsInText(IElement element) =>
        Inline.Contains(element.LocalName)
        && element.ParentElement is { } parent
        && _sizes[parent] > _sizes[element];

    // `id="related-objects"` above "Related objects" is the anchor of a chapter
    private bool IsNamedAfterItsHeading(IElement element) =>
        _headings.FirstIn(element) is { } heading
        && string.Equals(
            NameIn(element.Id!.Split('-', '_')),
            NameIn(SpacedText.StartOf(heading, LongestHeading, _cancellationToken).Split(' ')),
            StringComparison.OrdinalIgnoreCase);

    // Without the number of a chapter and the "s" some tools put in front of an id
    private static string NameIn(IEnumerable<string> words) =>
        string.Concat(words.SkipWhile(word => word is "s").SelectMany(word => word.Where(char.IsLetter)));

    private static bool IsAlways(IElement element) =>
        (Tags.Contains(element.LocalName) && element.ParentElement?.LocalName != "blockquote")
        || Roles.Contains(element.GetAttribute("role"))
        || element.ClassList.Any(Names.Contains)
        || Names.Contains(element.Id ?? "")
        || element.ClassList.Any(HasToken);

    private static bool IsHeader(IElement element) =>
        element.LocalName == "header"
        || element.GetAttribute("role") == "banner"
        || element.HasClass("header")
        || "header".Equals(element.Id, StringComparison.OrdinalIgnoreCase);

    private static bool IsSidebar(IElement element) =>
        element.ClassList.Append(element.Id).Any(name => WordsOf(name).Contains("sidebar"));

    private static bool IsAside(IElement element) =>
        element.LocalName == "aside" || element.GetAttribute("role") == "complementary";

    private static HashSet<IElement> InContent(IElement root, PageElements elements)
    {
        var inContent = new HashSet<IElement>();
        if (IsContent(root) || root.Ancestors().OfType<IElement>().Any(IsContent)) inContent.Add(root);

        foreach (var element in elements)
        {
            if (element.ParentElement is { } parent && (inContent.Contains(parent) || IsContent(parent)))
                inContent.Add(element);
        }

        return inContent;
    }

    private static bool IsContent(IElement element) =>
        element.LocalName is "main" or "article" or "section" || element.GetAttribute("role") == "main";

    private static bool HasLinkToken(IElement element) =>
        element.ClassList.Any(name => WordsOf(name).Any(LinkTokens.Contains));

    // `id="how-do-i-share-a-variable"` and `id="FOR-SHARE"` are anchors of a chapter
    private static bool IsAnchor(string id) => WordsOf(id).Length > LongestName || !id.Any(char.IsLower);

    private static string[] WordsOf(string? name) => name?.Split('-', '_') ?? [];

    // `site-sidebar` and `cookie_banner` name their kind in one of their words
    private static bool HasToken(string? name)
    {
        var words = WordsOf(name);

        return words.Any(Tokens.Contains) && !words.Any(Reviews.Contains);
    }
}
