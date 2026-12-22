using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// Hidden by attribute or inline style, unless it is most of the page: a modal or a script-shown page hides that
public static class HiddenElements
{
    private static readonly string[] Disclosures = ["tab-", "tabs", "accordion", "collaps", "panel"];

    // Read out in the place of what stands beside it
    private static readonly string[] Spoken =
        ["sr-only", "visually-hidden", "visuallyhidden", "screen-reader-text", "screen-reader-only"];

    // What a sentence may hold and still be one
    private static readonly string[] Marked = ["a", "abbr", "b", "strong", "i", "em"];

    public static void Remove(IElement body, CancellationToken cancellationToken)
    {
        SilenceSpoken(body, cancellationToken);
        var sizes = TextSizes.Of(body, cancellationToken);
        var half = sizes[body] / 2;
        var links = Descendants.Of(body.Elements(cancellationToken).Where(element => element.LocalName == "a"));
        var panels = new Dictionary<IElement, bool>();

        foreach (var element in body.Elements(cancellationToken))
        {
            var isWholePage = half > 0 && sizes[element] > half;
            if (isWholePage || IsShownByAClick(element, panels)) continue;
            if ((IsHidden(element) && !IsListed(element)) || IsTooltip(element)) element.Remove();
        }

        // One with a link in it is a badge or a card, not a hint
        bool IsTooltip(IElement element) => element.GetAttribute("role") == "tooltip" && !links.AnyIn(element);
    }

    // "Section one" is what a screen reader says for a visible "§ 1", and only one of them is the text of the page
    private static void SilenceSpoken(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var holders = Descendants.Of(elements.Where(element => !Marked.Contains(element.LocalName)));
        var previous = new Dictionary<IElement, IElement>();

        foreach (var element in elements)
        {
            if (element.ParentElement is not { } parent) continue;

            if (previous.TryGetValue(parent, out var shown) && IsSpoken(element) && IsShownText(shown))
            {
                shown.RemoveAttribute("aria-hidden");
                element.Remove();
                previous.Remove(parent);
                continue;
            }

            previous[parent] = element;
        }

        // An icon, a row of stars or a price in pieces reads better the way it is spoken
        bool IsShownText(IElement element) =>
            element.GetAttribute("aria-hidden") == "true"
            && !holders.AnyIn(element)
            && element.TextContent.Any(char.IsLetterOrDigit);
    }

    private static bool IsSpoken(IElement element) => element.WrapperClasses.Any(Spoken.Contains);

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

    // "Show more" shows the other rows of a table and items of a list, which stand in the page already
    private static bool IsListed(IElement element) =>
        element.LocalName is "tr" or "tbody" or "li" && element.GetAttribute("aria-hidden") != "true";

    private static bool HasNoDisplay(string? style) =>
        style is not null
        && style
            .Split(';')
            .Select(declaration => declaration.Split(':', 2))
            .Any(pair => pair.Length == 2
                && pair[0].Trim().Equals("display", StringComparison.OrdinalIgnoreCase)
                && pair[1].Trim().StartsWith("none", StringComparison.OrdinalIgnoreCase));
}
