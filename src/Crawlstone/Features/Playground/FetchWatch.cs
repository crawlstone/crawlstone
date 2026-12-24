using System.Collections.Concurrent;
using System.Diagnostics;
using Crawlstone.Engine.Features;
using Crawlstone.Features.Playground.Runs;

namespace Crawlstone.Features.Playground;

/// <summary>
/// Tells a run what is being done for it right now, read off the spans that fetching and the model leave in the run's
/// own trace. A run that joins a fetch somebody else started hears nothing.
/// </summary>
internal sealed class FetchWatch : IDisposable
{
    public const string FetchingSource = "Crawlstone.Fetching";

    public const string ModelSource = "Crawlstone.Extraction";

    // As FetchingTelemetry names the span of an attempt
    private const string AttemptPrefix = "fetch.";

    // As ExtractionTelemetry names the span of a talk with the model
    private const string ModelSpan = "extract.llm";

    private readonly ConcurrentDictionary<ActivityTraceId, Action<RunStep>> _runs = [];

    private readonly ActivityListener _listener;

    public FetchWatch()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name is FetchingSource or ModelSource or PlaygroundTelemetry.Name,
            Sample = Sample,
            ActivityStarted = Tell
        };

        ActivitySource.AddActivityListener(_listener);
    }

    /// <summary>Runs the work in a trace of its own; `onStep` is called on any thread.</summary>
    public async Task<T> RunAsync<T>(string name, Action<RunStep> onStep, Func<Task<T>> work)
    {
        // The circuit's own span would be the parent of every run in it
        System.Diagnostics.Activity.Current = null;
        using var run = PlaygroundTelemetry.Source.StartActivity(name)!;
        _runs[run.TraceId] = onStep;

        try
        {
            return await work();
        }
        finally
        {
            _runs.TryRemove(run.TraceId, out _);
        }
    }

    // Spans of other callers are left to the exporter, if there is one
    private ActivitySamplingResult Sample(ref ActivityCreationOptions<ActivityContext> options) =>
        options.Source.Name == PlaygroundTelemetry.Name || _runs.ContainsKey(options.Parent.TraceId)
            ? ActivitySamplingResult.PropagationData
            : ActivitySamplingResult.None;

    private void Tell(System.Diagnostics.Activity span)
    {
        if (StepOf(span.OperationName) is { } step && _runs.TryGetValue(span.TraceId, out var onStep)) onStep(step);
    }

    private static RunStep? StepOf(string span)
    {
        if (span == ModelSpan) return RunStep.Model;
        if (!span.StartsWith(AttemptPrefix, StringComparison.Ordinal)) return null;

        return Enum.TryParse<RunStep>(span[AttemptPrefix.Length..], ignoreCase: true, out var step)
            ? step
            : null;
    }

    public void Dispose() => _listener.Dispose();
}
