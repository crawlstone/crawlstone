namespace Crawlstone.Engine.Tests.Infrastructure.Errors.Support;

public static class CompatErrorAssertionExtensions
{
    extension(IScenarioResult result)
    {
        public CompatErrorAssertions Assert => new(result);
    }
}
