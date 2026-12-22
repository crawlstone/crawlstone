using System.Text.Json;
using System.Text.Json.Nodes;
using Flint.Infrastructure.Json;

namespace Flint.Features.Mapping;

/// <summary>The options of a map as the request log keeps them; the address is a field of the record.</summary>
internal static class LoggedMap
{
    public static string Of(MapRequest request)
    {
        var logged = JsonSerializer.SerializeToNode(request, FlintJson.Options)!.AsObject();
        logged.Remove("url");

        return logged.ToJsonString();
    }
}
