using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.MainContent;

namespace Crawlstone.Engine.Content.Cleanup;

/// <summary>
/// Removes what is hidden by attribute or inline style, unless that is most of the page.
/// </summary>
public static partial class HiddenElements
{
    private const int ComparedStart = 500;

    // Opening hours or measures in short lines, where the text of a picture of a program has a few words
    private const int MuchText = 300;

    private const int SomeRows = 60;

    private static readonly string[] Disclosures = ["tab-", "tabs", "accordion", "collaps", "panel"];

    // What Alpine.js runs by itself
    private static readonly string[] Openers =
        ["x-init", "x-intersect", "x-effect", "@load", "@scroll", "@resize", "x-on:load", "x-on:scroll", "x-on:resize"];

    // Read out in the place of what stands beside it
    private static readonly string[] Spoken =
        ["sr-only", "visually-hidden", "visuallyhidden", "screen-reader-text", "screen-reader-only"];

    // What a sentence may hold and still be one
    private static readonly string[] Marked = ["a", "abbr", "b", "strong", "i", "em"];

    // A modal, or a page a script shows, hides most of itself: that stays
    public static void Remove(IElement body, CancellationToken cancellationToken)
    {
        SilenceSpoken(body, cancellationToken);
        var sizes = TextSizes.Of(body, cancellationToken);
        var half = sizes[body] / 2;
        var elements = body.Elements(cancellationToken);
        var linked = new LinkedText(elements, sizes);
        var rows = Descendants.Of(elements.Where(element => element.LocalName is "li" or "tr"));
        var starts = new Dictionary<IElement, string>();
        var prose = new Prose(body, elements, _ => false);
        var links = Descendants.Of(elements.Where(element => element.LocalName == "a"));
        var openers = Descendants.Of(elements.Where(IsOpener));
        var formulas = FormulasIn(elements, sizes);
        var panels = new Dictionary<IElement, bool>();
        var previous = new Dictionary<IElement, IElement>();

        foreach (var element in elements)
        {
            var before = previous.GetValueOrDefault(element.ParentElement!);
            var isWholePage = half > 0 && sizes[element] > half;
            var isKept = isWholePage || IsShownByAClick(element, panels);

            if (isKept || !(IsUnseen(element) || IsTooltip(element) || IsSaidAgain(element, before)))
                previous[element.ParentElement!] = element;
            else
                element.Remove();
        }

        // A row that runs on without an end stands in the page twice
        bool IsSaidAgain(IElement element, IElement? before) =>
            before is not null
            && element.GetAttribute("aria-hidden") == "true"
            && sizes[element] > 0
            && sizes[element] == sizes[before]
            && StartOf(element) == StartOf(before);

        // Remembered, since many can repeat the same one
        string StartOf(IElement element) =>
            starts.TryGetValue(element, out var known)
                ? known
                : starts[element] = SpacedText.StartOf(element, ComparedStart, cancellationToken);

        // Wikipedia hides a formula and shows its picture
        bool IsUnseen(IElement element) =>
            (IsHidden(element) || IsClosed(element) || IsUnspoken(element))
            && !IsListed(element)
            && !IsAllFormula(element);

        bool IsClosed(IElement element) =>
            IsClosedByAlpine(element) && !IsOpener(element) && !openers.AnyIn(element);

        bool IsAllFormula(IElement element) =>
            formulas.TryGetValue(element, out var size) && size == sizes[element];

        // Closed answers and the slides beside the first are kept from a screen reader, their copies as well
        bool IsUnspoken(IElement element) =>
            element.GetAttribute("aria-hidden") == "true"
            && element.GetAttribute("role") is not ("text" or "heading")
            && ((prose[element] == 0 && linked.BesideLinksIn(element) < (rows.AnyIn(element) ? SomeRows : MuchText))
                || element.WrapperClasses.Any(IsCopy)
                || formulas.ContainsKey(element.ParentElement!));

        // One with a link in it is a badge or a card, not a hint
        bool IsTooltip(IElement element) => element.GetAttribute("role") == "tooltip" && !links.AnyIn(element);
    }

    // "Section one" is what a screen reader says for a visible "§ 1", and only one of them is the text of the page
    private static void SilenceSpoken(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var sizes = TextSizes.Of(body, cancellationToken);
        var holders = Descendants.Of(elements.Where(element => !Marked.Contains(element.LocalName)));
        var previous = new Dictionary<IElement, IElement>();

        foreach (var element in elements)
        {
            if (element.ParentElement is not { } parent) continue;

            var shown = previous.GetValueOrDefault(parent);

            if (shown is not null && IsSpoken(element) && IsShownText(shown))
            {
                // One of the two goes when it says what the other does, or the page says it twice
                if (!IsSame(shown, element) && Says(element, shown))
                {
                    shown.Remove();
                }
                else
                {
                    shown.RemoveAttribute("aria-hidden");
                    if (IsSame(shown, element)) element.Remove();
                }

                previous.Remove(parent);
                continue;
            }

            previous[parent] = element;
        }

        // An icon, a row of stars or a price in pieces reads better the way it is spoken
        bool IsShownText(IElement element) =>
            element.GetAttribute("aria-hidden") == "true"
            && !holders.AnyIn(element)
            && element
                .Nodes(cancellationToken)
                .OfType<IText>()
                .Any(text => text.Data.Any(char.IsLetterOrDigit));

        bool Says(IElement spoken, IElement shown) =>
            $" {StartOf(spoken)} ".Contains($" {StartOf(shown)} ", StringComparison.OrdinalIgnoreCase);

        string StartOf(IElement element) => SpacedText.StartOf(element, ComparedStart, cancellationToken);

        // Words for signs are longer; what is far longer says more, "4.8" and "Rated 4.8 out of 5 by 1,204 people"
        bool IsSame(IElement shown, IElement spoken) => sizes[spoken] <= 3 * sizes[shown] + 10;
    }

    private static bool IsSpoken(IElement element) => element.WrapperClasses.Any(Spoken.Contains);

    private static bool IsHidden(IElement element) =>
        element.HasAttribute("hidden")
        || HasNoDisplay(element.GetAttribute("style"));

    // Only a box with a state of its own, as a notice: a state on an element around it may open an answer, content
    private static bool IsClosedByAlpine(IElement element)
    {
        if (!element.HasAttribute("x-cloak") || element.GetAttribute("x-data") is not { } state) return false;
        var shown = (element.GetAttribute("x-show") ?? "").Trim();
        var named = StateNames()
            .Matches(state)
            .Where(name => name.Groups["name"].Value == shown)
            .ToList();

        return named.Count > 0 && named.All(name => name.Groups["closed"].Success);
    }

    private static bool IsOpener(IElement element) =>
        element.Attributes.Any(attribute =>
            Openers.Any(name => attribute.Name.StartsWith(name, StringComparison.Ordinal)));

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

    // How much of the text of each element is formulas
    private static Dictionary<IElement, int> FormulasIn(PageElements elements, TextSizes sizes)
    {
        var found = new Dictionary<IElement, int>();

        foreach (var formula in elements.Where(Formulas.IsFormula))
        {
            foreach (var above in formula.Ancestors().OfType<IElement>())
            {
                found[above] = found.GetValueOrDefault(above) + sizes[formula];
            }
        }

        return found;
    }

    // "Show more" shows the other rows of a table and items of a list, which stand in the page already
    private static bool IsCopy(string name) =>
        name.Contains("clone", StringComparison.OrdinalIgnoreCase)
        || name.Contains("duplicate", StringComparison.OrdinalIgnoreCase);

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

    // Each name of the state that starts closed or by the address of the page, and each that its code sets
    [GeneratedRegex(
        """
        (?<![\w$]) (?<name> [A-Za-z_$][\w$]*)
        (?:
            ['"]? \s* : \s*
            (?<closed>
                (?: false | !1 | 0 | null | undefined | '' | "" ) \s* (?: [,}] | $ )
                | [^,}]{0,80} \blocation\.search\b
            )
            | \s* = (?!=)
        )
        """,
        RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex StateNames();
}
