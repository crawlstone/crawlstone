using Flint.Infrastructure.Errors;

namespace Flint.Tests.Features.ApiKeys.Support;

public sealed class RefusalAssertions(Exception? exception)
{
    public FlintError Refused(ErrorCode code)
    {
        exception.Should().BeOfType<FlintException>();
        var error = ((FlintException)exception!).Error;
        error.Code.Should().Be(code);

        return error;
    }

    public void RefusedField(string field)
    {
        var error = Refused(ErrorCode.InvalidRequest);
        error.Details.Should().ContainKey(field);
    }
}
