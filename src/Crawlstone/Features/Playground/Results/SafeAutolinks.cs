using Crawlstone.Engine.Features;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax.Inlines;

namespace Crawlstone.Features.Playground.Results;

internal sealed class SafeAutolinks : HtmlObjectRenderer<AutolinkInline>
{
    protected override void Write(HtmlRenderer renderer, AutolinkInline link)
    {
        var address = WebAddress.LinkOf(link.IsEmail ? $"mailto:{link.Url}" : link.Url);
        if (address is not null) renderer.WriteLinkStart(address);

        renderer.WriteEscape(link.Url);
        if (address is not null) renderer.Write("</a>");
    }
}
