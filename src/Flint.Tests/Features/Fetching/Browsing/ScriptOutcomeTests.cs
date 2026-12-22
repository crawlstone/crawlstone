using System.Text.Json;
using Flint.Features.Fetching.Browsing;

namespace Flint.Tests.Features.Fetching.Browsing;

// What the page is trusted to send, and does not
public class ScriptOutcomeTests : UnitTestBase
{
    [Theory]
    [InlineData("\"number:1e1000\"", "returned a number that is too large or too long")]
    [InlineData("\"number:-1.5E-0020000\"", "returned a number that is too large or too long")]
    [InlineData("\"object:{\\\"a\\\":[1E+99999]}\"", "returned a number that is too large or too long")]
    [InlineData("7", "returned something Flint cannot pass on")]
    [InlineData("\"date:7\"", "returned something Flint cannot pass on")]
    [InlineData("\"string:\\\"\\ud83d\\\"\"", "returned text that is not valid Unicode")]
    [InlineData("\"string:\\\"\\\\uD83D\\\"\"", "returned text that is not valid Unicode")]
    [InlineData("\"object:{\\\"\\\\uDC00\\\":1}\"", "returned text that is not valid Unicode")]
    public void Given_An_Outcome_Flint_Cannot_Read_The_Action_Fails(string outcome, string why)
    {
        // Arrange
        using var document = JsonDocument.Parse(outcome);

        // Act
        var read = () => ScriptOutcome.Read(document.RootElement);

        // Assert
        read.Should().Throw<ActionFailedException>().WithMessage(why);
    }

    [Theory]
    [InlineData("1e999")]
    [InlineData("-0.5E-000999")]
    [InlineData("123456789012345678901234567890.5")]
    public void Given_A_Number_Only_Raw_Json_Can_Write_It_Is_The_Value(string number)
    {
        // Arrange
        using var document = JsonDocument.Parse($"\"object:{number}\"");

        // Act
        var output = ScriptOutcome.Read(document.RootElement);

        // Assert
        output.Value!.Value.GetRawText().Should().Be(number);
    }

    [Fact]
    public void Given_A_Number_Of_A_Thousand_Digits_It_Is_The_Value()
    {
        // Arrange
        var number = new string('9', 1000);
        using var document = JsonDocument.Parse($"\"object:{number}\"");

        // Act
        var output = ScriptOutcome.Read(document.RootElement);

        // Assert
        output.Value!.Value.GetRawText().Should().Be(number);
    }

    [Fact]
    public void Given_A_Number_Of_More_Than_A_Thousand_Digits_The_Action_Fails()
    {
        // Arrange
        using var document = JsonDocument.Parse($"\"object:{new string('9', 1001)}\"");

        // Act
        var read = () => ScriptOutcome.Read(document.RootElement);

        // Assert
        read.Should().Throw<ActionFailedException>().WithMessage("returned a number that is too large or too long");
    }
}
