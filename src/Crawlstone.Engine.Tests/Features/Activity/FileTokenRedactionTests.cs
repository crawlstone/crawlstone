using Crawlstone.Engine.Features.Activity;

namespace Crawlstone.Engine.Tests.Features.Activity;

public class FileTokenRedactionTests : UnitTestBase
{
    [Fact]
    public void Given_A_Span_Of_A_File_No_Part_Of_It_Holds_The_Token()
    {
        // Arrange
        var token = new string('t', 43);
        using var redaction = new FileTokenRedaction();
        using var span = new System.Diagnostics.Activity($"GET /files/{token}");
        span.SetTag("url.path", $"/files/{token}");
        span.SetTag("url.full", $"https://crawlstone.example/files/{token}?a=b");
        span.SetTag("http.response.status_code", 200);

        // Act
        redaction.OnEnd(span);

        // Assert
        span.DisplayName.Should().Be("GET /files/redacted");
        span.GetTagItem("url.path").Should().Be("/files/redacted");
        span.GetTagItem("url.full").Should().Be("https://crawlstone.example/files/redacted?a=b");
        span.GetTagItem("http.response.status_code").Should().Be(200);
    }
}
