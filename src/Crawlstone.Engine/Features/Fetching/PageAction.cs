using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// One step in the browser, told apart by <c>type</c>.
/// </summary>
[JsonConverter(typeof(PageActionConverter))]
public abstract record PageAction;
