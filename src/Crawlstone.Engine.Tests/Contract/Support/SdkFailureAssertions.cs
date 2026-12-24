using Firecrawl.Exceptions;

namespace Crawlstone.Engine.Tests.Contract.Support;

internal sealed class SdkFailureAssertions(Exception? exception)
{
    // An app catches by type, so a more specific one is a difference too
    public void Failed<T>(int status, string code) where T : FirecrawlException
    {
        exception.Should().BeOfType<T>();
        var failure = (T)exception!;
        failure.StatusCode.Should().Be(status);
        failure.ErrorCode.Should().Be(code);
        failure.Message.Should().NotBeNullOrWhiteSpace();
        failure.Message.Should().NotBe($"HTTP {status} error");
    }
}
