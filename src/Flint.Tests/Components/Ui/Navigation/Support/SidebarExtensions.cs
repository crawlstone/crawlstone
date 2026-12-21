using AngleSharp.Dom;
using Flint.Components.Ui.Navigation;
using Microsoft.AspNetCore.Components.Web;

namespace Flint.Tests.Components.Ui.Navigation.Support;

public static class SidebarExtensions
{
    extension(IRenderedComponent<Sidebar> cut)
    {
        public IElement Toggle() => cut.Find(".sidebar-header button");

        public Task ToggleAsync() => cut.Toggle().ClickAsync(new MouseEventArgs());

        public IReadOnlyList<string> ItemLabels() =>
            [.. cut.FindAll(".sidebar-item-link").Select(link => link.TextContent.Trim())];
    }
}
