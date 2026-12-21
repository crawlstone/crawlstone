using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// Controls and their labels say nothing to a reader; a button that is a heading does
public static class FormControls
{
    public static void Remove(IElement body, CancellationToken cancellationToken)
    {
        foreach (var element in body.Elements(cancellationToken))
        {
            switch (element.LocalName)
            {
                case "button" when element.Closest("h1,h2,h3,h4,h5,h6,summary,dt") is not null:
                    element.Unwrap();
                    break;

                case "button" or "select" or "textarea":
                    element.Remove();
                    break;

                case "input" when element.GetAttribute("type") != "checkbox":
                    element.Remove();
                    break;

                case "label" when IsControlLabel(element):
                    element.Remove();
                    break;
            }
        }
    }

    private static bool IsControlLabel(IElement label) =>
        label.Closest("form") is not null && label.QuerySelector("input[type='checkbox']") is null;
}
