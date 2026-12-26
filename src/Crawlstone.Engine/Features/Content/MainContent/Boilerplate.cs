using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.MainContent;

// Markup is certain, a name is a suspicion that sentences outweigh
/// <summary>
/// Tells the headers, menus, sidebars and banners of a page from its content.
/// </summary>
public sealed class Boilerplate
{
    private const double MostlyLinks = 0.5;

    // Every ingredient of a recipe can be a link, with its amount beside it
    private const double OnlyLinks = 0.75;

    // Beside this much text a list of links is no content, however long it is
    private const int Article = 500;

    // Sentences that make a box named after a list of links something else
    private const int SomeProse = 120;

    // What stands at the side of a page or above it has a few of its own
    private const int MuchProse = 500;

    // Excerpts of other pages have a link each
    private const int ProsePerLink = 200;

    // Text that is no link: a list of related pages with a line on each has less
    private const int LongestList = 1_500;

    // A dialog says a few sentences, a page shown in one is no notice
    private const int LongestDialog = 1_500;

    // What a `<main>` holds at least that is the page's own
    private const int SomeText = 200;

    private const int ShortestWord = 3;

    // What a generator writes into a class is no name
    private const int LongestClass = 200;

    private const int LongArticle = 2_000;

    private const int LongestHeading = 200;

    // Words of an id that names a kind of block
    private const int LongestName = 3;

    private static readonly string[] Tags = ["footer", "nav", "dialog"];

    private static readonly string[] Roles =
        ["contentinfo", "navigation", "dialog", "alertdialog", "search"];

    private static readonly HashSet<string> Tokens = new(StringComparer.OrdinalIgnoreCase)
    {
        "menu", "breadcrumb", "breadcrumbs", "share", "sharing", "social", "related", "advert", "advertisement", "ads"
    };

    // These speak in sentences themselves
    private static readonly HashSet<string> Notices = new(StringComparer.OrdinalIgnoreCase)
    {
        "cookie", "cookies", "consent", "newsletter", "comments", "commentlist", "respond", "accept", "gdpr",
        "onetrust", "cookiebanner", "cookiebar", "cookieconsent"
    };

    // WordPress names a post or a product after what it is about: `category-cookies`
    private static readonly string[] Subjects = ["category-", "tag-", "product_cat-", "product_tag-"];

    private static readonly HashSet<string> Dialogs = new(["modal"], StringComparer.OrdinalIgnoreCase);

    // `has-sidebar` is what stands beside one
    private static readonly HashSet<string> Layouts =
        new(["has", "with", "no", "without", "hide", "hides"], StringComparer.OrdinalIgnoreCase);

    // Names that menus share with much else
    private static readonly HashSet<string> LinkTokens =
        new(["dropdown", "switcher", "nav", "offcanvas"], StringComparer.OrdinalIgnoreCase);

    // What buyers say of a product is part of its page, under whatever name
    private static readonly HashSet<string> Reviews = new(["review", "reviews"], StringComparer.OrdinalIgnoreCase);

    // Whole names only: `card-header` heads a card, not the page
    private static readonly HashSet<string> Frames =
        new(["footer", "navbar", "navigation"], StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> Skips = new(["skip", "skiplink"], StringComparer.OrdinalIgnoreCase);

    private static readonly string[] Panes = ["tab-pane", "tab-content"];

    private static readonly HashSet<string> Sidebars = new(["sidebar"], StringComparer.OrdinalIgnoreCase);

    private static readonly string[] Headings = ["h1", "h2", "h3", "h4", "h5", "h6"];

    // A heading, a row or a term is named after what it says, or is a table's or a list's own header
    private static readonly string[] Texts = [.. Headings, "tr", "th", "thead", "tfoot", "dt", "dd"];

    // `<a class="product-modal">` in a sentence is a word of it
    private static readonly string[] Inline = ["a", "span", "b", "strong", "i", "em", "small", "code", "abbr"];

    private readonly TextSizes _sizes;

    private readonly LinkedText _links;

    private readonly Prose _prose;

    private readonly LinkCounts _linkCounts;

    private readonly Descendants _headings;

    private readonly Descendants _headlines;

    private readonly Descendants _lastHeadlines;

    private readonly Descendants _titles;

    private readonly Descendants _menus;

    private readonly Descendants _tables;

    // Prices or measures, and no table that only lays out a menu
    private readonly IReadOnlySet<IElement> _facts;

    private readonly IReadOnlySet<IElement> _inHeadings;

    private readonly IReadOnlySet<IElement> _inContent;

    private readonly CancellationToken _cancellationToken;

    // The header of the page, its menus and all below them
    private readonly HashSet<IElement> _inHead;

    // Whether the page has a `<main>` that says something
    private readonly bool _hasMain;

    private readonly HashSet<IElement> _found;

    private Boilerplate(IElement root, TextSizes sizes, CancellationToken cancellationToken)
    {
        var elements = root.Elements(cancellationToken);
        _sizes = sizes;
        _cancellationToken = cancellationToken;
        _links = new LinkedText(elements, sizes);
        _prose = new Prose(root, elements, IsFrame);
        _headings = Descendants.Of(elements.Where(element => Headings.Contains(element.LocalName)));
        var linked = elements.Within("a");
        var links = Descendants.Of(elements.Where(element => element.LocalName == "a"));
        var headlines = elements
            .Where(element => Headings.Contains(element.LocalName))
            .Where(element => linked.Contains(element) || links.AnyIn(element))
            .ToList();
        _headlines = Descendants.Of(headlines);
        _lastHeadlines = Descendants.Of(headlines.AsEnumerable().Reverse());
        var headed = Descendants.Of(elements.Where(element => element.LocalName == "th"));
        _facts = elements
            .Where(element => element.LocalName == "table" && headed.AnyIn(element))
            .Where(element => _links.ShareOf(element) < MostlyLinks)
            .ToHashSet();
        _tables = Descendants.Of(elements.Where(element => _facts.Contains(element) && IsLongTable(element)));
        _menus = Descendants.Of(elements.Where(IsFrame));
        _titles = Descendants.Of(elements.Where(element => element.LocalName == "h1"));
        _inHeadings = elements.Within(Headings);
        _inContent = InContent(root, elements);
        _linkCounts = new LinkCounts(elements, IsNamedLikeAList);
        _inHead = InHead(elements);
        _hasMain = elements.Any(element => IsMain(element) && sizes[element] >= SomeText && !_inHead.Contains(element));
        _found = [.. elements.Where(IsBoilerplate)];
    }

    /// <summary>
    /// Finds the boilerplate below the root; the sizes are those of the root.
    /// </summary>
    public static Boilerplate In(IElement root, TextSizes sizes, CancellationToken cancellationToken) =>
        new(root, sizes, cancellationToken);

    public static void Strip(IElement root, CancellationToken cancellationToken)
    {
        var elements = root.Elements(cancellationToken);
        var sizes = TextSizes.Of(root, cancellationToken);
        var boilerplate = In(root, sizes, cancellationToken);

        foreach (var element in elements.Where(element => boilerplate.Goes(element, root)))
        {
            element.Remove();
        }
    }

    /// <summary>
    /// Whether the element stands in a header, a menu or a footer, whatever its size.
    /// </summary>
    public bool IsInHead(IElement element) => _inHead.Contains(element);

    /// <summary>
    /// The text of an element that is no link.
    /// </summary>
    public int BesideLinksIn(IElement element) => _links.BesideLinksIn(element);

    public bool IsHeadline(IElement element) => Headings.Contains(element.LocalName);

    /// <summary>
    /// The prose of an element, that in its frame aside.
    /// </summary>
    public int ProseOf(IElement element) => _prose[element];

    /// <summary>
    /// Whether the element is left out of the part it stands in.
    /// </summary>
    public bool Goes(IElement element, IElement part) =>
        _found.Contains(element)
        && (_sizes[element] <= _sizes[part] / 2
            || IsLongMenu(element, _sizes[part])
            || IsLongTalk(element, part)
            || IsBesideMain(element));

    // Hundreds of comments below an article, where a forum has little beside them
    private bool IsLongTalk(IElement element, IElement part) =>
        _prose[part] - _prose[element] >= LongArticle && IsNamed(element, Notices);

    // The menus of a shop can hold more sentences than the page they lead to
    private bool IsBesideMain(IElement element) =>
        _hasMain
        && !_inContent.Contains(element)
        && (IsFrame(element) || (IsHeader(element) && !_titles.AnyIn(element)));

    // The menu of a large manual is longer than most of its pages
    private bool IsLongMenu(IElement element, int whole) =>
        whole - _sizes[element] >= Article && _links.ShareOf(element) >= OnlyLinks;

    private bool IsBoilerplate(IElement element)
    {
        if (IsSkipLink(element)) return true;
        if (Texts.Contains(element.LocalName) || _inHeadings.Contains(element) || IsInText(element)) return false;
        if (IsFrame(element) || IsNotice(element)) return true;
        if (IsHeadOfModule(element)) return false;
        if (element.ClassList.Any(HasToken)) return !Speaks(element, SomeProse);

        // What heads or accompanies an article belongs to it: its title and date, its ingredients, a quote
        if (IsHeader(element))
        {
            return _inContent.Contains(element)
                ? IsHeadOfNothing(element)
                : !IsIntroduction(element);
        }

        if (IsSidebar(element)) return IsBeside(element) || IsListOfLinks(element, MostlyLinks);
        if (IsAside(element)) return IsBeside(element) || IsListOfLinks(element, OnlyLinks);

        return _links.ShareOf(element) >= MostlyLinks
            ? HasToken(element.Id) || (!IsPane(element) && element.ClassList.Append(element.Id).Any(HasLinkToken))
            : HasToken(element.Id)
                && !IsAnchor(element.Id!)
                && !IsNamedAfterItsHeading(element)
                && !Speaks(element, SomeProse);
    }

    // With linked headlines it is a column of news on a front page, a list has a plain title or none
    private bool IsListOfLinks(IElement element, double share) =>
        _links.ShareOf(element) >= share && _headlines.FirstIn(element) == _lastHeadlines.FirstIn(element);

    // Sentences of its own, more than the lines below the links of a list; or so much that it is no row of buttons
    private bool Speaks(IElement element, int prose) =>
        _prose[element] >= Math.Max(prose, ProsePerLink * _linkCounts[element])
        || (_links.BesideLinksIn(element) >= LongestList && _links.ShareOf(element) < OnlyLinks)
        || _facts.Contains(element)
        || _tables.AnyIn(element);

    // No calendar, which many a sidebar has
    private bool IsLongTable(IElement table) => _links.BesideLinksIn(table) >= SomeProse;

    private bool IsBeside(IElement element) => !_inContent.Contains(element) && !Speaks(element, MuchProse);

    // The page's title with a sentence below it, which many pages put above their `<main>`
    private bool IsIntroduction(IElement header) =>
        _titles.AnyIn(header)
            ? _prose[header] >= SomeProse || (_prose[header] > 0 && _links.ShareOf(header) < MostlyLinks)
            : _prose[header] >= MuchProse && !_hasMain;

    private bool IsNotice(IElement element) =>
        element.LocalName != "article"
        && !IsMain(element)
        && (IsNamed(element, Notices) || (IsNamed(element, Dialogs) && _prose[element] <= LongestDialog));

    private bool IsNamed(IElement element, HashSet<string> kinds) =>
        element.ClassList.Any(name => Names(name, kinds) && !Subjects.Any(name.StartsWith))
        || (Names(element.Id, kinds) && !IsAnchor(element.Id!) && !IsNamedAfterItsHeading(element));

    // "Skip to content"
    private static bool IsSkipLink(IElement element) =>
        element.LocalName == "a"
        && element.GetAttribute("href")?.Contains('#') == true
        && element.ClassList.Any(name => Names(name, Skips));

    private static bool IsNamedLikeAList(IElement element) =>
        IsFrame(element) || IsSidebar(element) || element.ClassList.Any(HasToken) || HasToken(element.Id);

    // `<header><h2>Science</h2></header>` heads a part of a front page, which has no menu in it
    private bool IsHeadOfModule(IElement element) =>
        element.LocalName == "header"
        && _sizes[element] <= LongestHeading
        && _headings.AnyIn(element)
        && !_titles.AnyIn(element)
        && !_menus.AnyIn(element);

    private bool IsHeadOfNothing(IElement header) =>
        !_headings.AnyIn(header) && _links.ShareOf(header) >= MostlyLinks;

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

    private static bool IsFrame(IElement element) =>
        (Tags.Contains(element.LocalName) && element.ParentElement?.LocalName != "blockquote")
        || Roles.Contains(element.GetAttribute("role"))
        || element.ClassList.Any(Frames.Contains)
        || Frames.Contains(element.Id ?? "");

    private static bool IsHeader(IElement element) =>
        element.LocalName == "header"
        || element.GetAttribute("role") == "banner"
        || element.HasClass("header")
        || "header".Equals(element.Id, StringComparison.OrdinalIgnoreCase);

    private static bool IsSidebar(IElement element) =>
        element.ClassList.Append(element.Id).Any(name => Names(name, Sidebars));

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
        element.LocalName is "article" or "section" || IsMain(element);

    private static bool IsMain(IElement element) =>
        element.LocalName == "main" || element.GetAttribute("role") == "main";

    private HashSet<IElement> InHead(PageElements elements)
    {
        var inHead = new HashSet<IElement>();

        foreach (var element in elements)
        {
            var isHead = IsFrame(element) || (IsHeader(element) && !_inContent.Contains(element));
            if (isHead || (element.ParentElement is { } parent && inHead.Contains(parent))) inHead.Add(element);
        }

        return inHead;
    }

    private static bool HasLinkToken(string? name)
    {
        var words = WordsOf(name);

        return words.Any(LinkTokens.Contains) && !words.Any(Layouts.Contains);
    }

    // Bootstrap calls the panes below its tabs `nav-home` and what holds them `nav-tabContent`
    private static bool IsPane(IElement element) =>
        element.GetAttribute("role") == "tabpanel" || element.ClassList.Any(Panes.Contains);

    // `id="how-do-i-share-a-variable"` and `id="FOR-SHARE"` are anchors of a chapter
    private static bool IsAnchor(string id) => WordsOf(id).Count > LongestName || !id.Any(char.IsLower);

    // `consent-banner`, `consent_banner` and `consentBanner`, but `mwAds` is an id some program made up
    private static IReadOnlyList<string> WordsOf(string? name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > LongestClass) return [];

        var words = new List<string>();
        var start = 0;

        for (var index = 1; index <= name.Length; index++)
        {
            var isEnd = index == name.Length
                || name[index] is '-' or '_'
                || (index - start >= ShortestWord && char.IsUpper(name[index]) && char.IsLower(name[index - 1]));
            if (!isEnd) continue;

            words.Add(name[start..index].Trim('-', '_'));
            start = index;
        }

        return words;
    }

    // `site-sidebar` and `cookie_banner` name their kind in one of their words
    private static bool HasToken(string? name) => Names(name, Tokens);

    private static bool Names(string? name, HashSet<string> kinds)
    {
        var words = WordsOf(name);

        return words.Any(kinds.Contains) && !words.Any(Reviews.Contains) && !words.Any(Layouts.Contains);
    }
}
