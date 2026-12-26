namespace Crawlstone.Tests.Components.ApiKeys.Support;

public static class RefusalAssertionExtensions
{
    extension(Exception? exception)
    {
        public RefusalAssertions Assert => new(exception);
    }
}
