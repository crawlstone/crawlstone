using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// Definition lists and disclosure widgets: the term or summary in bold, what belongs to it as blocks below
public static class DefinitionPreparation
{
    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        foreach (var element in body.Elements(cancellationToken))
        {
            switch (element.LocalName)
            {
                case "dt" or "summary":
                    Embolden(element);
                    break;

                case "dl" or "dd" or "details":
                    element.Rename("div");
                    break;
            }
        }
    }

    private static void Embolden(IElement term)
    {
        var paragraph = term.Rename("p");
        if (paragraph.QuerySelector("p,div,h1,h2,h3,h4,h5,h6,ul,ol,table,pre") is not null) return;

        var strong = paragraph.Owner!.CreateElement("strong");

        while (paragraph.FirstChild is { } child)
        {
            strong.AppendChild(child);
        }

        paragraph.AppendChild(strong);
    }
}
