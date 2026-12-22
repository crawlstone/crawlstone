using System.Diagnostics;

namespace Flint.Features.Playground;

internal static class PlaygroundTelemetry
{
    public const string Name = "Flint.Playground";

    public static ActivitySource Source { get; } = new(Name);
}
