using AngleSharp.Dom;
using Crawlstone.Components.Ui.Navigation;

namespace Crawlstone.Tests.Components.Ui.Navigation.Support;

public static class BreadcrumbsExtensions
{
    extension(IRenderedComponent<Breadcrumbs> cut)
    {
        public IReadOnlyList<IElement> Crumbs() => [.. cut.FindAll("ol > li")];

        public IReadOnlyList<string> CrumbTexts() => [.. cut.Crumbs().Select(crumb => crumb.TextContent.Trim())];

        // Each link as "address name", so one assertion checks both in order
        public IReadOnlyList<string> Links() =>
            [.. cut.FindAll("a").Select(link => $"{link.GetAttribute("href")} {link.TextContent.Trim()}")];

        public IElement CurrentPage() => cut.Find("[aria-current=page]");
    }
}
