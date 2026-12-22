using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// Hidden by attribute or inline style, unless it is most of the page: a modal or a script-shown page hides that
public static class HiddenElements
{
    private static readonly string[] Disclosures = ["tab-", "tabs", "accordion", "collaps", "panel"];

    public static void Remove(IElement body, CancellationToken cancellationToken)
    {
        var sizes = TextSizes.Of(body, cancellationToken);
        var half = sizes[body] / 2;
        var panels = new Dictionary<IElement, bool>();

        foreach (var element in body.Elements(cancellationToken))
        {
            var isWholePage = half > 0 && sizes[element] > half;
            if (IsHidden(element) && !IsShownByAClick(element, panels) && !isWholePage) element.Remove();
        }
    }

    private static bool IsHidden(IElement element) =>
        element.HasAttribute("hidden")
        || (element.GetAttribute("aria-hidden") == "true" && element.GetAttribute("role") is not ("text" or "heading"))
        || HasNoDisplay(element.GetAttribute("style"));

    // The other panes of tabbed code and the closed answers of an accordion are content
    private static bool IsShownByAClick(IElement element, Dictionary<IElement, bool> panels) =>
        element.GetAttribute("role") == "tabpanel"
        || element.ClassList.Any(IsDisclosure)
        || (element.ParentElement is { } parent && HoldsPanels(parent, panels));

    // Remembered, since a parent has as many children as a page likes
    private static bool HoldsPanels(IElement parent, Dictionary<IElement, bool> panels)
    {
        if (panels.TryGetValue(parent, out var known)) return known;

        var holds = parent.WrapperClasses.Any(IsDisclosure);
        panels[parent] = holds;
        return holds;
    }

    private static bool IsDisclosure(string name) =>
        Disclosures.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase));

    private static bool HasNoDisplay(string? style) =>
        style is not null
        && style
            .Split(';')
            .Select(declaration => declaration.Split(':', 2))
            .Any(pair => pair.Length == 2
                && pair[0].Trim().Equals("display", StringComparison.OrdinalIgnoreCase)
                && pair[1].Trim().StartsWith("none", StringComparison.OrdinalIgnoreCase));
}
