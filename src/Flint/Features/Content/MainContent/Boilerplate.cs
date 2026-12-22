using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.MainContent;

// Headers, menus, sidebars and banners, unless one of them holds most of the text
public static class Boilerplate
{
    private static readonly string[] Tags = ["header", "footer", "nav", "aside", "dialog"];

    private static readonly string[] Roles =
        ["banner", "contentinfo", "navigation", "complementary", "dialog", "alertdialog", "search"];

    private static readonly HashSet<string> Tokens = new(StringComparer.OrdinalIgnoreCase)
    {
        "sidebar", "menu", "breadcrumb", "breadcrumbs", "cookie", "cookies", "consent", "newsletter", "share",
        "sharing", "social", "related", "comments", "advert", "advertisement", "ads", "modal"
    };

    // Whole names only: `card-header` heads a card, not the page
    private static readonly HashSet<string> Names =
        new(["header", "footer", "navbar", "navigation"], StringComparer.OrdinalIgnoreCase);

    public static void Strip(IElement root, CancellationToken cancellationToken)
    {
        var sizes = TextSizes.Of(root, cancellationToken);
        var half = sizes[root] / 2;

        foreach (var element in root.Elements(cancellationToken))
        {
            if (IsBoilerplate(element) && sizes[element] <= half) element.Remove();
        }
    }

    public static IReadOnlySet<IElement> In(IElement root, CancellationToken cancellationToken) =>
        root
            .Elements(cancellationToken)
            .Where(IsBoilerplate)
            .ToHashSet();

    private static bool IsBoilerplate(IElement element) =>
        Tags.Contains(element.LocalName)
        || Roles.Contains(element.GetAttribute("role"))
        || element.ClassList.Any(Names.Contains)
        || Names.Contains(element.Id ?? "")
        || element.ClassList.Any(HasToken)
        || HasToken(element.Id);

    // `site-sidebar` and `cookie_banner` name their kind in one of their words
    private static bool HasToken(string? name) => name is not null && name.Split('-', '_').Any(Tokens.Contains);
}
