using System.Net.Http;
using System.Net.Sockets;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Microsoft.Playwright;
using Npgsql;

namespace Crawlstone.Engine.Tests.Infrastructure.Telemetry;

public class ErrorTextTests : UnitTestBase
{
    [Theory]
    [InlineData("Connection refused (shop.example:443)", "Connection refused ([…])")]
    [InlineData("No route to host [2001:db8::7]:5432", "No route to host [[…]")]
    [InlineData("The mail to anna@shop.example can't be sent.", "The mail to […] can't be sent.")]
    [InlineData("Failed to connect to 203.0.113.7", "Failed to connect to […]")]
    [InlineData("GET https://shop.example/a?q=red+shoes timed out", "GET […] timed out")]
    [InlineData("The input string 'Anna's red shoes' was not in a correct format.",
        "The input string […] was not in a correct format.")]
    [InlineData("invalid input syntax for type integer: \"red shoes\"", "invalid input syntax for type integer: […]")]
    [InlineData("The text 'red shoes never ends", "The text […]")]
    [InlineData("The key crawlstone_aOKFicfycJ1khsYpE8dUS6dv expired", "The key […] expired")]
    [InlineData("An item with the same key has already been added. Key: Anna Schmidt",
        "An item with the same key has already been added. Key: […]")]
    [InlineData("Wrong value\nActual value was red shoes.", "Wrong value")]
    [InlineData("The certificate is invalid: PartialChain", "The certificate is invalid: PartialChain")]
    [InlineData("The timeout of 30 seconds is over", "The timeout of 30 seconds is over")]
    public void Given_A_Message_Its_Plain_Words_Stay_And_The_Rest_Is_Masked(string message, string expected)
    {
        // Act
        var text = ErrorText.Of(new HttpRequestException(message));

        // Assert
        text.Should().Be(expected);
    }

    [Fact]
    public void Given_An_Error_Of_Postgres_Its_Code_Table_And_Constraint_Stay()
    {
        // Arrange
        var refused = new PostgresException(
            messageText: "duplicate key value violates unique constraint \"one_mail\"",
            severity: "ERROR",
            invariantSeverity: "ERROR",
            sqlState: PostgresErrorCodes.UniqueViolation,
            detail: "Key (mail)=(anna@shop.example) already exists.",
            tableName: "mt_doc_person",
            constraintName: "one_mail");

        // Act
        var text = ErrorText.Of(refused);

        // Assert
        text.Should().Be("23505: duplicate key value violates unique constraint […] (mt_doc_person, one_mail)");
    }

    [Fact]
    public void Given_An_Error_Of_Our_Own_Its_Code_Is_The_Message()
    {
        // Arrange
        var error = new CrawlstoneError(ErrorCode.DnsFailed, "The host intranet was not found");

        // Act
        var text = ErrorText.Of(new CrawlstoneException(error));

        // Assert
        text.Should().Be(nameof(ErrorCode.DnsFailed));
    }

    [Fact]
    public void Given_Words_That_Can_Be_Those_Of_A_Page_There_Is_No_Message()
    {
        // Act
        var text = ErrorText.Of(new PlaywrightException("red shoes"));

        // Assert
        text.Should().BeNull();
    }

    [Fact]
    public void Given_A_Known_Error_Inside_That_The_Message_Repeats_Its_Words_Stay()
    {
        // Arrange
        var refused = new SocketException((int)SocketError.ConnectionRefused, "Connection refused");
        var failed = new HttpRequestException("Connection refused (shop.example:443)", refused);

        // Act
        var text = ErrorText.Of(failed);

        // Assert
        text.Should().Be("Connection refused ([…])");
    }

    [Fact]
    public void Given_Words_Of_A_Page_Inside_That_The_Message_Repeats_They_Are_Masked()
    {
        // Arrange
        var inside = new AggregateException(new PlaywrightException("red"), new PlaywrightException("red shoes"));

        // Act
        var text = ErrorText.Of(new InvalidOperationException("The page said red shoes", inside));

        // Assert
        text.Should().Be("The page said […]");
    }

    [Fact]
    public void Given_Several_Errors_The_Message_Names_None_Of_Them()
    {
        // Arrange
        var several = new AggregateException(new PlaywrightException("red"), new PlaywrightException("red shoes"));

        // Act
        var text = ErrorText.Of(several);

        // Assert
        text.Should().Be("One or more errors occurred.");
    }
}
