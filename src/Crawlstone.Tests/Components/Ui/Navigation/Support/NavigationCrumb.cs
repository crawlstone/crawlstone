namespace Crawlstone.Tests.Components.Ui.Navigation.Support;

public sealed record NavigationCrumb(string Href, string Text)
{
    // How BreadcrumbsExtensions.Links reads a link
    public string Link => $"{Href} {Text}";
}
