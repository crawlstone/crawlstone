using System.Text.Json.Serialization;

namespace Crawlstone.Features.Fetching;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScrapeAction : PageAction;
