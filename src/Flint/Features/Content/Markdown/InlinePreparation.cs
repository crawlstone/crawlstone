using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// Plain text for what Markdown has no sign for, one mark for neighbouring emphasis, headings on one line
public static class InlinePreparation
{
    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        foreach (var element in body.Elements(cancellationToken))
        {
            if (element.Parent is null) continue;

            switch (element.LocalName)
            {
                // The converter sees a task box only when it stands in the item itself
                case "label" when element.QuerySelector("input[type='checkbox']") is not null:
                    element.Unwrap();
                    break;

                case "sup" or "sub" or "kbd" or "mark":
                    element.Unwrap();
                    break;

                case "h1" or "h2" or "h3" or "h4" or "h5" or "h6":
                    PrepareHeading(element);
                    break;

                case "strong" or "b" or "em" or "i":
                    MergeFollowing(element, cancellationToken);
                    break;
            }
        }
    }

    private static void PrepareHeading(IElement heading)
    {
        foreach (var line in heading.QuerySelectorAll("br").ToList())
        {
            line.Parent!.ReplaceChild(heading.Owner!.CreateTextNode(" "), line);
        }

        if (string.IsNullOrWhiteSpace(heading.TextContent) && heading.QuerySelector("img") is null) heading.Remove();
    }

    private static void MergeFollowing(IElement emphasis, CancellationToken cancellationToken)
    {
        while (emphasis.NextSibling is IElement next && FamilyOf(next) == FamilyOf(emphasis))
        {
            cancellationToken.ThrowIfCancellationRequested();

            while (next.FirstChild is { } child)
            {
                emphasis.AppendChild(child);
            }

            next.Remove();
        }
    }

    private static string FamilyOf(IElement element) =>
        element.LocalName switch
        {
            "b" => "strong",
            "i" => "em",
            var name => name
        };
}
