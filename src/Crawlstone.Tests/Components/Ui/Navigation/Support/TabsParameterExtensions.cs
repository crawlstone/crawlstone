using Microsoft.AspNetCore.Components;
using Crawlstone.Components.Ui.Navigation;

namespace Crawlstone.Tests.Components.Ui.Navigation.Support;

public static class TabsParameterExtensions
{
    extension(ComponentParameterCollectionBuilder<TabItem> item)
    {
        public ComponentParameterCollectionBuilder<TabItem> Showing(NavigationTab tab) =>
            item
                .Add(part => part.Value, tab.Value)
                .Add(part => part.Title, tab.Title)
                .AddChildContent(tab.Content);
    }

    extension(ComponentParameterCollectionBuilder<Tabs> tabs)
    {
        // One fragment for every item: a re-render takes ChildContent once, where a first render adds it per item
        public ComponentParameterCollectionBuilder<Tabs> WithItems(params IEnumerable<NavigationTab> items) =>
            tabs.Add(parameter => parameter.ChildContent, ItemsOf(items));
    }

    private static RenderFragment ItemsOf(IEnumerable<NavigationTab> items) =>
        builder =>
        {
            foreach (var tab in items)
            {
                builder.OpenComponent<TabItem>(0);
                builder.AddComponentParameter(1, nameof(TabItem.Value), tab.Value);
                builder.AddComponentParameter(2, nameof(TabItem.Title), tab.Title);
                builder.AddComponentParameter(3, nameof(TabItem.ChildContent), TextOf(tab.Content));
                builder.CloseComponent();
            }
        };

    private static RenderFragment TextOf(string text) => builder => builder.AddContent(0, text);
}
