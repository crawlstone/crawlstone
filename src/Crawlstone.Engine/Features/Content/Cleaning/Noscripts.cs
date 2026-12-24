using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

// A page fetched without scripts may hold its content in <noscript> alone
public static class Noscripts
{
    public static void Resolve(IElement body, bool isRendered, CancellationToken cancellationToken)
    {
        var found = body
            .Elements(cancellationToken)
            .Where(element => element.LocalName == "noscript")
            .ToList();
        if (found.Count == 0) return;

        var sizes = TextSizes.Of(body, cancellationToken);
        var inside = found.Sum(element => sizes[element]);
        var isContent = !isRendered && inside > sizes[body] - inside;

        foreach (var element in found)
        {
            if (isContent)
                element.Unwrap();
            else
                element.Remove();
        }
    }
}
