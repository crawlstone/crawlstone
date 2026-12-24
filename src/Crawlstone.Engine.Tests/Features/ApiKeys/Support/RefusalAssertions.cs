using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Tests.Features.ApiKeys.Support;

public sealed class RefusalAssertions(Exception? exception)
{
    public CrawlstoneError Refused(ErrorCode code)
    {
        exception.Should().BeOfType<CrawlstoneException>();
        var error = ((CrawlstoneException)exception!).Error;
        error.Code.Should().Be(code);

        return error;
    }

    public void RefusedField(string field)
    {
        var error = Refused(ErrorCode.InvalidRequest);
        error.Details.Should().ContainKey(field);
    }
}
