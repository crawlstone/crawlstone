using Crawlstone.Engine.Features;
using Markdig.Renderers;

namespace Crawlstone.Features.Playground.Results;

internal static class HtmlRendererExtensions
{
    extension(HtmlRenderer renderer)
    {
        // In a tab of its own, which can't reach back and isn't told where it came from
        public void WriteLinkStart(string address)
        {
            renderer.Write("<a href=\"");
            renderer.WriteEscapeUrl(address);
            renderer.Write("\" target=\"_blank\" rel=\"noopener noreferrer\">");
        }
    }
}
