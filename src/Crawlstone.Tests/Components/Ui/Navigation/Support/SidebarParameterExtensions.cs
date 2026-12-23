using Crawlstone.Components.Ui.Navigation;

namespace Crawlstone.Tests.Components.Ui.Navigation.Support;

public static class SidebarParameterExtensions
{
    extension(ComponentParameterCollectionBuilder<SidebarItem> item)
    {
        public ComponentParameterCollectionBuilder<SidebarItem> Showing(NavigationLink link) =>
            item
                .Add(part => part.Href, link.Href)
                .Add(part => part.Icon, link.Icon)
                .Add(part => part.Label, link.Label);
    }

    extension(ComponentParameterCollectionBuilder<SidebarGroup> group)
    {
        public ComponentParameterCollectionBuilder<SidebarGroup> Holding(IEnumerable<NavigationLink> links)
        {
            foreach (var link in links)
            {
                group.AddChildContent<SidebarItem>(item => item.Showing(link));
            }

            return group;
        }
    }
}
