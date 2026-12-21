namespace Flint.Tests.Testing;

// Every wait in the suite reads one of these; a passing test never waits for its timeout, so generous is cheap
public static class Timeouts
{
    // Generous, the first command of a run also pays for Wolverine's handler codegen
    public static TimeSpan Tracked { get; } = TimeSpan.FromSeconds(60);

    public static TimeSpan Projection { get; } = TimeSpan.FromSeconds(30);

    // bUnit's own one second is short on a loaded machine
    public static TimeSpan Render { get; } = TimeSpan.FromSeconds(10);
}
