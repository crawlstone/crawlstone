using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>How far to scroll: a number of pixels, one `viewport`, or `max`.</summary>
[JsonConverter(typeof(ScrollAmountConverter))]
public sealed record ScrollAmount(ScrollUnit Unit, int Pixels = 0);
