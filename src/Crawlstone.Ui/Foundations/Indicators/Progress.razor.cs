using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Foundations.Indicators;

/// <summary>
/// How far a task has come, as a bar; without a value it shows that work goes on for an unknown time.
/// </summary>
public partial class Progress
{
    /// <summary>
    /// What progresses, for screen readers ("Letters sent").
    /// </summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    /// <summary>
    /// The amount done, from 0 to <see cref="Max"/>; null for an indeterminate bar.
    /// </summary>
    [Parameter]
    public double? Value { get; set; }

    /// <summary>
    /// The total; zero or less means nothing is left to do, so the bar shows complete.
    /// </summary>
    [Parameter]
    public double Max { get; set; } = 100;

    /// <summary>
    /// The value as a person says it ("40 of 120 letters"), read instead of a percentage.
    /// </summary>
    [Parameter]
    public string? ValueText { get; set; }

    // A total of zero or less leaves nothing to do, so the bar shows done instead of dividing by it
    private double Total => Math.Max(Max, 0);

    private double? Done =>
        Value switch
        {
            null or double.NaN => null,
            { } value => Math.Clamp(value, 0, Total)
        };

    private double? Fraction =>
        Done switch
        {
            null => null,
            _ when Total == 0 => 1,
            { } done => done / Total
        };

    private string State =>
        Fraction switch
        {
            null => "indeterminate",
            >= 1 => "complete",
            _ => "loading"
        };

    // The indicator scales by the fraction, so the bar animates on the compositor instead of reflowing
    private string? IndicatorStyle =>
        Fraction is { } fraction
            ? $"--progress: {Invariant(fraction)}"
            : null;

    private static string Invariant(double number) => number.ToString("0.####", CultureInfo.InvariantCulture);
}
