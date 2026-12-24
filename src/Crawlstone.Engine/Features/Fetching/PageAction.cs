using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>One step in the browser, told apart by `type` (docs/plan/10-api-and-compat.md §2.3).</summary>
[JsonConverter(typeof(PageActionConverter))]
public abstract record PageAction;
