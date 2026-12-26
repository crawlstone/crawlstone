using Crawlstone.Components.Activity;

namespace Crawlstone.Tests.Components.Activity.Support;

public static class RequestLogPageExtensions
{
    extension(IRenderedComponent<RequestLogPage> cut)
    {
        // What the button for new requests says
        public string Offer() => cut.Find("[role=status] button").TextContent.Trim();
    }
}
