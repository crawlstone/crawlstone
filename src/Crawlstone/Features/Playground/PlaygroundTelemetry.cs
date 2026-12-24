using System.Diagnostics;
using Crawlstone.Engine.Features;

namespace Crawlstone.Features.Playground;

internal static class PlaygroundTelemetry
{
    public const string Name = "Crawlstone.Playground";

    public static ActivitySource Source { get; } = new(Name);
}
