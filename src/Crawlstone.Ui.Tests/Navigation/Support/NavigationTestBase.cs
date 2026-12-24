using Crawlstone.Ui.Navigation.Sidebars;
using Crawlstone.Ui.Navigation.TabLists;

namespace Crawlstone.Ui.Tests.Navigation.Support;

public abstract class NavigationTestBase : ComponentTestBase
{
    protected NavigationTestData Navigation => Data.Navigation;

    protected IRenderedComponent<Sidebar> RenderSidebar() => RenderSidebar(_ => { });

    // A sidebar named by the catalog with one group of the catalog's links, after whatever the test sets on it
    protected IRenderedComponent<Sidebar> RenderSidebar(
        Action<ComponentParameterCollectionBuilder<Sidebar>> parameters) =>
        Render<Sidebar>(builder =>
        {
            builder.Add(sidebar => sidebar.Label, Navigation.SidebarLabel);
            parameters(builder);

            builder.AddChildContent<SidebarGroup>(group => group
                .Add(part => part.Heading, Navigation.GroupHeading)
                .Holding(Navigation.GroupLinks));
        });

    protected IRenderedComponent<Tabs> RenderTabs() => RenderTabs(_ => { });

    // The catalog's tabs, after whatever the test sets on the tabs themselves
    protected IRenderedComponent<Tabs> RenderTabs(Action<ComponentParameterCollectionBuilder<Tabs>> parameters) =>
        Render<Tabs>(builder =>
        {
            parameters(builder);

            foreach (var tab in Navigation.Tabs)
            {
                builder.AddChildContent<TabItem>(item => item.Showing(tab));
            }
        });
}
