using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// Controls and their labels say nothing to a reader; a button that is a heading does
public static class FormControls
{
    public static void Remove(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var inHeadings = elements.Within("h1", "h2", "h3", "h4", "h5", "h6", "summary", "dt");
        var inForms = elements.Within("form");
        var boxes = Descendants.Of(elements.Where(IsCheckbox));

        foreach (var element in elements)
        {
            switch (element.LocalName)
            {
                case "button" when inHeadings.Contains(element):
                    element.Unwrap();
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
    }

    private static bool IsCheckbox(IElement element) =>
        element.LocalName == "input" && element.GetAttribute("type") == "checkbox";
}
