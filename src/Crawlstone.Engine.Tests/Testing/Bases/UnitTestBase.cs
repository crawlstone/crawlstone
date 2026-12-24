namespace Crawlstone.Engine.Tests.Testing.Bases;

// The base of a test without a host and without a render
public abstract class UnitTestBase
{
    public TestDataCollection Data { get; } = new(TestFaker.ForCurrentTest());

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;
}
