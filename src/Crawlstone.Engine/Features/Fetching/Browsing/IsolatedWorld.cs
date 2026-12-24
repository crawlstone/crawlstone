using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

internal static class IsolatedWorld
{
    /// <summary>The context of a world beside the page's own in its main frame.</summary>
    public static async Task<int> CreateAsync(ICDPSession session, string name)
    {
        var tree = await session.SendAsync("Page.getFrameTree");
        var frame = tree!.Value
            .GetProperty("frameTree")
            .GetProperty("frame")
            .GetProperty("id")
            .GetString()!;

        var parameters = new Dictionary<string, object>
        {
            ["frameId"] = frame,
            ["worldName"] = name
        };

        var world = await session.SendAsync("Page.createIsolatedWorld", parameters);

        return world!.Value.GetProperty("executionContextId").GetInt32();
    }

    /// <summary>Gives every world of the name a function that tells Crawlstone a text, unseen by the page.</summary>
    public static Task BindAsync(ICDPSession session, string name, string function) =>
        session.SendAsync("Runtime.addBinding", new Dictionary<string, object>
        {
            ["name"] = function,
            ["executionContextName"] = name
        });
}
