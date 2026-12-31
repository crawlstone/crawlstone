using Crawlstone.Engine.Tests.Infrastructure.Telemetry.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Crawlstone.Engine.Tests.Infrastructure.Telemetry;

public class ExportedLogTests(TelemetryFixture fixture) : TestBase(fixture), IClassFixture<TelemetryFixture>
{
    private const string Secret = "secret-91d2e4";

    [Fact]
    public void Given_A_Failure_Its_Types_And_Its_Stack_Are_Exported_Without_Their_Messages()
    {
        // Arrange
        const string category = "Crawlstone.Failing";
        var failure = Fail();

        // Act
        LoggerOf(category).LogWarning(failure, "The page {PageId} failed", 7);

        // Assert
        var exported = fixture.Logs.Of(category);
        exported.Should().Contain(typeof(InvalidOperationException).FullName);
        exported.Should().Contain(typeof(TimeoutException).FullName);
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
            throw new InvalidOperationException($"outside {Secret}", new TimeoutException($"inside {Secret}"));
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }
}
