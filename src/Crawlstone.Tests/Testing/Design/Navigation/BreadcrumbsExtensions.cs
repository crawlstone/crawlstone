using AngleSharp.Dom;
using Crawlstone.Ui.Navigation.BreadcrumbTrails;

namespace Crawlstone.Tests.Testing.Design.Navigation;

public static class BreadcrumbsExtensions
{
    extension(IRenderedComponent<Breadcrumbs> cut)
    {
        // Each link as "address name", so one assertion checks both in order
        public IReadOnlyList<string> Links() =>
            [.. cut.FindAll("a").Select(link => $"{link.GetAttribute("href")} {link.TextContent.Trim()}")];
    }
}
