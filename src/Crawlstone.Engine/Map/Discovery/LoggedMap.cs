using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Map.Requests;

namespace Crawlstone.Engine.Map.Discovery;

// The options of a map as the request log keeps them; the address is a field of the record
internal static class LoggedMap
{
    public static string Of(MapRequest request)
    {
        var logged = JsonSerializer.SerializeToNode(request, CrawlstoneJson.Options)!.AsObject();
        logged.Remove("url");

        return logged.ToJsonString();
    }
}
