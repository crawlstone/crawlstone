using System.Diagnostics;

namespace Crawlstone.Dashboard.Playground.Runs;

internal static class PlaygroundTelemetry
{
    public const string Name = "Crawlstone.Dashboard.Playground";

    public static ActivitySource Source { get; } = new(Name);
}
