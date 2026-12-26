using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// How far to scroll: a number of pixels, one <c>viewport</c>, or <c>max</c>.
/// </summary>
/// <param name="Unit">What the distance is measured in.</param>
/// <param name="Pixels">The number of pixels, used only with <see cref="ScrollUnit.Pixels"/>.</param>
[JsonConverter(typeof(ScrollAmountConverter))]
public sealed record ScrollAmount(ScrollUnit Unit, int Pixels = 0);
