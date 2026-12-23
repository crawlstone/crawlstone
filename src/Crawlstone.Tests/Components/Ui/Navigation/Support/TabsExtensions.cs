using AngleSharp.Dom;
using Microsoft.AspNetCore.Components.Web;
using Crawlstone.Components.Ui.Navigation;

namespace Crawlstone.Tests.Components.Ui.Navigation.Support;

public static class TabsExtensions
{
    extension(IRenderedComponent<Tabs> cut)
    {
        public IReadOnlyList<string> TabTitles() =>
            [.. cut.FindAll("[role=tab]").Select(tab => tab.TextContent.Trim())];

        public IElement SelectedTab() => cut.Find("[role=tab][aria-selected=true]");

        public IElement Tab(NavigationTab tab) =>
            cut
                .FindAll("[role=tab]")
                .Single(element => element.TextContent.Trim() == tab.Title);

        public IElement Panel(NavigationTab tab) => cut.Find($"#{cut.Tab(tab).GetAttribute("aria-controls")}");

        // Keys reach the tabs from the selected tab, the only one in the tab order
        public Task PressOnTabsAsync(string key) => cut.SelectedTab().KeyDownAsync(new KeyboardEventArgs { Key = key });
    }
}
