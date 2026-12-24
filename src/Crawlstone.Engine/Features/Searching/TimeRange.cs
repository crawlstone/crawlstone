using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>A preset such as `week`, or the days `from` to `to`.</summary>
[JsonConverter(typeof(TimeRangeConverter))]
public sealed record TimeRange(TimeRangePreset? Preset, DateOnly? From = null, DateOnly? To = null);
