using Microsoft.AspNetCore.Components;
using Crawlstone.Components.Ui.Navigation;

namespace Crawlstone.Tests.Components.Ui.Navigation.Support;

public static class BreadcrumbsParameterExtensions
{
    extension(ComponentParameterCollectionBuilder<BreadcrumbItem> item)
    {
        public ComponentParameterCollectionBuilder<BreadcrumbItem> Showing(NavigationCrumb crumb) =>
            item
                .Add(part => part.Href, crumb.Href)
                .AddChildContent(crumb.Text);
    }

    extension(ComponentParameterCollectionBuilder<Breadcrumbs> trail)
    {
        // One fragment for every item: a re-render takes ChildContent once, where a first render adds it per item
        public ComponentParameterCollectionBuilder<Breadcrumbs> WithCrumbs(
            params IEnumerable<NavigationCrumb> crumbs) =>
            trail.Add(parameter => parameter.ChildContent, CrumbsOf(crumbs));
    }

    private static RenderFragment CrumbsOf(IEnumerable<NavigationCrumb> crumbs) =>
        builder =>
        {
            foreach (var crumb in crumbs)
            {
                builder.OpenComponent<BreadcrumbItem>(0);
                builder.AddComponentParameter(1, nameof(BreadcrumbItem.Href), crumb.Href);
                builder.AddComponentParameter(2, nameof(BreadcrumbItem.ChildContent), TextOf(crumb.Text));
                builder.CloseComponent();
            }
        };

    private static RenderFragment TextOf(string text) => builder => builder.AddContent(0, text);
}
