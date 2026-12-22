using System.Collections.Concurrent;
using System.Diagnostics;
using Flint.Features.Fetching;

namespace Flint.Features.Playground;

/// <summary>
/// Tells a run how its page is being fetched right now, read off the spans the fetching leaves in the run's own
/// trace. A run that joins a fetch somebody else started hears nothing.
/// </summary>
internal sealed class FetchWatch : IDisposable
{
    public const string FetchingSource = "Flint.Fetching";

    // As FetchingTelemetry names the span of an attempt
    private const string AttemptPrefix = "fetch.";

    private readonly ConcurrentDictionary<ActivityTraceId, Action<FetchRung>> _runs = [];

    private readonly ActivityListener _listener;

    public FetchWatch()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name is FetchingSource or PlaygroundTelemetry.Name,
            Sample = Sample,
            ActivityStarted = Tell
        };

        ActivitySource.AddActivityListener(_listener);
    }

    /// <summary>Runs the work in a trace of its own; `onRung` is called on any thread.</summary>
    public async Task<T> RunAsync<T>(string name, Action<FetchRung> onRung, Func<Task<T>> work)
    {
        // The circuit's own span would be the parent of every run in it
        System.Diagnostics.Activity.Current = null;
        using var run = PlaygroundTelemetry.Source.StartActivity(name)!;
        _runs[run.TraceId] = onRung;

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
        if (!span.OperationName.StartsWith(AttemptPrefix, StringComparison.Ordinal)) return;
        if (!_runs.TryGetValue(span.TraceId, out var onRung)) return;

        if (Enum.TryParse<FetchRung>(span.OperationName[AttemptPrefix.Length..], ignoreCase: true, out var rung))
            onRung(rung);
    }

    public void Dispose() => _listener.Dispose();
}
