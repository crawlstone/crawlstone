using Flint.Infrastructure.Errors;

namespace Flint.Tests.Testing.Assertions;

public sealed class FailureAssertions(Func<Task> act)
{
    public async Task<FlintError> FailsWithAsync(ErrorCode code)
    {
        var exception = await Record.ExceptionAsync(act);
        exception.Should().BeOfType<FlintException>();

        var error = ((FlintException)exception!).Error;
        error.Code.Should().Be(code, error.Message);

        return error;
    }
}
