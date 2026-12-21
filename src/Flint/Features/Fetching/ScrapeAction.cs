using System.Text.Json.Serialization;

namespace Flint.Features.Fetching;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScrapeAction : PageAction;
