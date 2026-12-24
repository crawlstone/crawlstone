namespace Crawlstone.Engine.Tests.Testing.Assertions;

public static class Listings
{
    // One entry per line, so a failure reads as a to-do list
    public static string Of<T>(IEnumerable<T> entries) =>
        $"every entry breaks the convention:{Environment.NewLine}"
        + string.Join(Environment.NewLine, entries);
}
