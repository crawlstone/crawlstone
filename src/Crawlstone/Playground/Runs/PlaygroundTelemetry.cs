using System.Diagnostics;

namespace Crawlstone.Playground.Runs;

internal static class PlaygroundTelemetry
{
    public const string Name = "Crawlstone.Playground";

    public static ActivitySource Source { get; } = new(Name);
}
