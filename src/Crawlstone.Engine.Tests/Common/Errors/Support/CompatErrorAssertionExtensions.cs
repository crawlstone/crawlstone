namespace Crawlstone.Engine.Tests.Common.Errors.Support;

public static class CompatErrorAssertionExtensions
{
    extension(IScenarioResult result)
    {
        public CompatErrorAssertions Assert => new(result);
    }
}
