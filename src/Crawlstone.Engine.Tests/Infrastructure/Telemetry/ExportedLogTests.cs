using Crawlstone.Engine.Tests.Infrastructure.Telemetry.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Crawlstone.Engine.Tests.Infrastructure.Telemetry;

public class ExportedLogTests(TelemetryFixture fixture) : TestBase(fixture), IClassFixture<TelemetryFixture>
{
    private const string Secret = "secret-91d2e4";

    [Fact]
    public void Given_A_Failure_It_Is_Exported_With_What_Is_Private_Masked()
    {
        // Arrange
        const string category = "Crawlstone.Failing";
        var failure = Fail();

        // Act
        LoggerOf(category).LogWarning(failure, "The page {PageId} failed", 7);

        // Assert
        var exported = fixture.Logs.Of(category);
        exported.Should().Contain("exception.message=The work failed for […]");
        exported.Should().Contain("System.InvalidOperationException: The work failed for […]");
        exported.Should().Contain("System.TimeoutException: No answer from […]");
        exported.Should().Contain(nameof(Fail));
        exported.Should().NotContain(Secret);
    }

    [Fact]
    public void Its_Text_Has_The_Values_In_It()
    {
        // Arrange
        const string category = "Crawlstone.Telling";

        // Act
        LoggerOf(category).LogWarning("The page {PageId} failed", 7);

        // Assert
        fixture.Logs.Of(category).Should().StartWith("The page 7 failed");
    }

    private ILogger LoggerOf(string category) =>
        Host.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(category);

    private static Exception Fail()
    {
        try
        {
            throw new InvalidOperationException(
                $"The work failed for {Secret}", new TimeoutException($"No answer from {Secret}"));
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }
}
