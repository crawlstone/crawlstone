using AngleSharp.Dom;
using Crawlstone.Ui.Navigation.TabLists;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Tests.Testing.Design.Navigation;

public static class TabsExtensions
{
    extension(IRenderedComponent<Tabs> cut)
    {
        public IElement Tab(NavigationTab tab) =>
            cut
                .FindAll("[role=tab]")
                .Single(element => element.TextContent.Trim() == tab.Title);
    }
}
