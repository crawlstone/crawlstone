using Flint.Components.Ui.Navigation;

namespace Flint.Tests.Components.Ui.Navigation.Support;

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
}
