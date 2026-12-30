using Crawlstone.Ui.Primitives;

namespace Crawlstone.Ui.Overlays.Popovers;

/// <summary>
/// A line of a <see cref="ChartTooltip"/>: a mark in the color the chart draws it in, its name and its number.
/// </summary>
public sealed record ChartTooltipRow(string Label, string Value, Tone Tone = Tone.Neutral);
