using Crawlstone.Engine.Features;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax.Inlines;

namespace Crawlstone.Features.Playground.Results;

// An image is only linked to: loading it would tell the page's site who reads here, from inside the network
internal sealed class SafeLinks : HtmlObjectRenderer<LinkInline>
{
    protected override void Write(HtmlRenderer renderer, LinkInline link)
    {
        // A picture that is a link stands for that link's text, and HTML knows no link within a link
        var address = IsWithinLink(link)
            ? null
            : WebAddress.LinkOf(link.GetDynamicUrl?.Invoke() ?? link.Url);

        if (address is not null) renderer.WriteLinkStart(address);

        if (link.IsImage) renderer.Write("Image");
        if (link is { IsImage: true, FirstChild: not null }) renderer.Write(": ");
        renderer.WriteChildren(link);

        if (address is not null) renderer.Write("</a>");
    }

    // Markdig's own search for a parent begins with the link itself
    private static bool IsWithinLink(LinkInline link)
    {
        for (var parent = link.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is LinkInline) return true;
        }

        return false;
    }
}
