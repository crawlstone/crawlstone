using Crawlstone.Ui.Navigation.Sidebars;

namespace Crawlstone.Ui.Tests.Navigation.Support;

public static class SidebarExtensions
{
    extension(IRenderedComponent<Sidebar> cut)
    {
        public IReadOnlyList<string> ItemLabels() =>
            [.. cut.FindAll(".sidebar-item-link").Select(link => link.TextContent.Trim())];
    }
}
