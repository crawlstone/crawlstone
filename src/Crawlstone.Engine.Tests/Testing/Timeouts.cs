namespace Crawlstone.Engine.Tests.Testing;

// Every wait in the suite reads one of these; a passing test never waits for its timeout, so generous is cheap
public static class Timeouts
{
    // Generous, the first command of a run also pays for Wolverine's handler codegen
    public static TimeSpan Tracked { get; } = TimeSpan.FromSeconds(60);

    public static TimeSpan Projection { get; } = TimeSpan.FromSeconds(30);

    // The limit of a fetch that is meant to succeed
    public static TimeSpan Fetch { get; } = TimeSpan.FromSeconds(30);

    // The limit of a fetch that is meant to run into it, which every such test waits for
    public static TimeSpan ShortFetch { get; } = TimeSpan.FromMilliseconds(500);

    // Reading megabytes once takes a fraction of it, reading them again for each character takes minutes
    public static TimeSpan LinearWork { get; } = TimeSpan.FromSeconds(5);

    // bUnit's own one second is short on a loaded machine
    public static TimeSpan Render { get; } = TimeSpan.FromSeconds(10);
}
