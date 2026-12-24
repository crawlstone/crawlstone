namespace Crawlstone.Engine.Tests.Testing.Assertions;

public static class FailureAssertionExtensions
{
    extension(Func<Task> act)
    {
        public FailureAssertions Assert => new(act);
    }
}
