using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Tests.Features.Extraction.Support;

namespace Crawlstone.Engine.Tests.Features.Extraction;

public class LlmOptionsTests : UnitTestBase
{
    [Theory]
    [InlineData("", true)]
    [InlineData(" https://api.openai.com/v1 ", true)]
    [InlineData("http://ollama:11434/v1", true)]
    [InlineData("ollama:11434", false)]
    [InlineData("https://name:password@model.test/v1", false)]
    [InlineData("https://model.test/v1?key=1", false)]
    public void An_Address_Is_A_Plain_Web_Address(string address, bool isTaken)
    {
        // Arrange
        var options = new LlmOptions { BaseUrl = address };

        // Act
        var isValid = IsValid(options);

        // Assert
        isValid.Should().Be(isTaken);
    }

    [Fact]
    public void Given_A_Key_With_A_Line_Break_It_Is_Refused_Without_Being_Quoted()
    {
        // Arrange
        var key = Data.Of<ExtractionTestData>().Key;
        var problems = new List<ValidationResult>();
        var options = new LlmOptions { ApiKey = $"{key}\n{key}" };

        // Act
        Validator.TryValidateObject(options, new ValidationContext(options), problems, validateAllProperties: true);

        // Assert
        problems.Should().ContainSingle();
        problems[0].ErrorMessage.Should().NotContain(key);
    }

    private static bool IsValid(LlmOptions options) =>
        Validator.TryValidateObject(options, new ValidationContext(options), null, validateAllProperties: true);
}
