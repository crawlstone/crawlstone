using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Tests.Testing.Assertions;

public sealed class FailureAssertions(Func<Task> act)
{
    public async Task<CrawlstoneError> FailsWithAsync(ErrorCode code)
    {
        var exception = await Record.ExceptionAsync(act);
        exception.Should().BeAssignableTo<CrawlstoneException>();

        var error = ((CrawlstoneException)exception!).Error;
        error.Code.Should().Be(code, error.Message);

        return error;
    }

    public async Task<TException> ThrowsAsync<TException>() where TException : Exception
    {
        var exception = await Record.ExceptionAsync(act);
        exception.Should().BeOfType<TException>();

        return (TException)exception!;
    }
}
