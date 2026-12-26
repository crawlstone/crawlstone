using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// Removes form controls and their labels, except buttons that are headings or questions.
/// </summary>
public static class FormControls
{
    private static readonly string[] Actions =
        ["copy", "share", "edit", "link", "permalink", "expand", "collapse", "toggle", "write", "show", "view",
            "see", "open", "close", "follow", "subscribe", "add"];

    private const string HeadingLike = "h1,h2,h3,h4,h5,h6,summary,dt";

    // "Help?" is a button
    private const int ShortestQuestion = 12;

    public static void Remove(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var sizes = TextSizes.Of(body, cancellationToken);
        var inHeadings = elements.Within("h1", "h2", "h3", "h4", "h5", "h6", "summary", "dt");
        var headings = Descendants.Of(elements.Where(IsHeading));
        var inForms = elements.Within("form");
        var boxes = Descendants.Of(elements.Where(IsCheckbox));

        foreach (var element in elements)
        {
            switch (element.LocalName)
            {
                case "button" when IsWholeHeading(element) || IsHeadingOf(element) || headings.AnyIn(element):
                    element.Unwrap();
                    break;

                case "button" when IsQuestion(element):
                    element.Rename("p");
                    break;

                case "button" or "select" or "textarea":
                    element.Remove();
                    break;

                case "input" when !IsCheckbox(element):
                    element.Remove();
                    break;

                case "label" when inForms.Contains(element) && !boxes.AnyIn(element):
                    element.Remove();
                    break;
            }
        }

        // "Copy link" beside the words of a heading is none of them, a title beside its anchor is all of them
        bool IsWholeHeading(IElement button) =>
            inHeadings.Contains(button)
            && button.Closest(HeadingLike) is { } heading
            && (sizes[heading] == sizes[button] || (sizes[heading] <= 2 * sizes[button] && !IsAction(button)));
    }

    private static bool IsHeading(IElement element) =>
        element.LocalName is "h1" or "h2" or "h3" or "h4" or "h5" or "h6";

    // `<div role="heading"><button>`, the head of an accordion
    private static bool IsHeadingOf(IElement button) =>
        button.ParentElement?.GetAttribute("role") == "heading"
        || button.ParentElement?.ParentElement?.GetAttribute("role") == "heading";

    private static bool IsAction(IElement button) =>
        Actions.Contains(SpacedText.Of(button.TextContent).Split(' ')[0].ToLowerInvariant());

    // Asked by a click, answered below: an answer alone says little
    private static bool IsQuestion(IElement button) =>
        TextSizes.Visible(button.TextContent) >= ShortestQuestion
        && button.TextContent.AsSpan().TrimEnd() is [.., '?' or '？' or '؟'];

    private static bool IsCheckbox(IElement element) =>
        element.LocalName == "input" && element.GetAttribute("type") == "checkbox";
}
