using System.Net.Sockets;
using Flint.Features.Jobs;
using Flint.Infrastructure.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Flint.Tests.Infrastructure.Hosting;

public class StartFailureTests : UnitTestBase
{
    [Fact]
    public void Given_A_Failure_Of_A_Library_The_Innermost_Message_Is_Told_Too()
    {
        // Arrange
        var cause = new InvalidOperationException("password authentication failed");
        var failure = new InvalidOperationException("The migration failed.", cause);

        // Act
        var reason = StartFailure.ReasonOf(failure);

        // Assert
        reason.Should().Be("The migration failed. password authentication failed");
    }

    [Fact]
    public void Given_A_Database_That_Refuses_The_Setting_Is_Named()
    {
        // Arrange
        var refused = new NpgsqlException("password authentication failed");
        var unknown = new SocketException((int)SocketError.HostNotFound);

        // Act
        var reasons = new[] { StartFailure.ReasonOf(refused), StartFailure.ReasonOf(unknown) };

        // Assert
        reasons.Should().OnlyContain(reason => reason.Contains("ConnectionStrings:Flint"));
        reasons[0].Should().Contain("password authentication failed");
    }

    [Fact]
    public void Given_Several_Wrong_Settings_Each_Is_Named()
    {
        // Arrange
        var jobs = new OptionsValidationException("", typeof(JobsOptions), ["The field Pages at once must be more."]);
        var other = new OptionsValidationException("", typeof(ShutdownOptions), ["Flint:Other is wrong"]);

        // Act
        var reason = StartFailure.ReasonOf(new AggregateException(jobs, other));

        // Assert
        reason.Should().Be("Flint:Jobs:Workers: The field Pages at once must be more.; Flint:Other is wrong");
    }
}
