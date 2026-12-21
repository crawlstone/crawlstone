using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// Hidden by attribute or inline style, unless it is most of the page: a modal or a script-shown page hides that
public static class HiddenElements
{
    public static void Remove(IElement body, CancellationToken cancellationToken)
    {
        var sizes = TextSizes.Of(body, cancellationToken);
        var half = sizes[body] / 2;

        foreach (var element in body.Elements(cancellationToken))
        {
            if (IsHidden(element) && !IsTabPanel(element) && (sizes[element] <= half || half == 0)) element.Remove();
        }
    }

    private static bool IsHidden(IElement element) =>
        element.HasAttribute("hidden")
        || (element.GetAttribute("aria-hidden") == "true" && element.GetAttribute("role") is not ("text" or "heading"))
        || HasNoDisplay(element.GetAttribute("style"));

    // The other panes of tabbed code and text are content a click shows
    private static bool IsTabPanel(IElement element) =>
        element.GetAttribute("role") == "tabpanel"
        || element.ClassList.Any(name => name.StartsWith("tab-", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("tabs", StringComparison.OrdinalIgnoreCase));

    private static bool HasNoDisplay(string? style) =>
        style is not null
        && style
            .Split(';')
            .Select(declaration => declaration.Split(':', 2))
            .Any(pair => pair.Length == 2
                && pair[0].Trim().Equals("display", StringComparison.OrdinalIgnoreCase)
                && pair[1].Trim().StartsWith("none", StringComparison.OrdinalIgnoreCase));
}
