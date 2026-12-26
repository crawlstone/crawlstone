using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// The time a search is narrowed to: a preset, or the days from and to.
/// In JSON the preset's name, or an object with both days.
/// </summary>
/// <param name="Preset">A span up to now, <c>null</c> when days are named.</param>
/// <param name="From">The first day, <c>null</c> with a preset.</param>
/// <param name="To">The last day, <c>null</c> with a preset.</param>
[JsonConverter(typeof(TimeRangeConverter))]
public sealed record TimeRange(TimeRangePreset? Preset, DateOnly? From = null, DateOnly? To = null);
