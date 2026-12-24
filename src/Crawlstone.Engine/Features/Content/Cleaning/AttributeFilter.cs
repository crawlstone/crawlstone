using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

// The cleaned HTML keeps what carries meaning; styles, scripts and hooks of the page's own design go
public static class AttributeFilter
{
    private static readonly string[] Kept =
        ["href", "src", "alt", "title", "colspan", "rowspan", "start", "lang", "dir"];

    public static void Apply(IElement body, CancellationToken cancellationToken)
    {
        foreach (var element in body.Elements(cancellationToken))
        {
            var dropped = element.Attributes
                .Select(attribute => attribute.Name)
                .Where(name => !IsKept(element, name))
                .ToList();

            foreach (var name in dropped)
            {
                element.RemoveAttribute(name);
            }
        }
    }

    private static bool IsKept(IElement element, string name) =>
        Kept.Contains(name)
        || (name == "class" && element.LocalName is "code" or "pre")
        || (name == "id" && element.LocalName is "h1" or "h2" or "h3" or "h4" or "h5" or "h6")
        || (name is "type" or "checked" && element.LocalName == "input");
}
