namespace Crawlstone.Ui.Tests.Testing;

// Every wait in the suite reads one of these; a passing test never waits for its timeout, so generous is cheap
public static class Timeouts
{
    // bUnit's own one second is short on a loaded machine
    public static TimeSpan Render { get; } = TimeSpan.FromSeconds(10);
}
