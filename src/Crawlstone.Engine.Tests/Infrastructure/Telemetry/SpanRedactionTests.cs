using System.Diagnostics;
using Crawlstone.Engine.Infrastructure.Telemetry;

namespace Crawlstone.Engine.Tests.Infrastructure.Telemetry;

public class SpanRedactionTests : UnitTestBase
{
    [Theory]
    [InlineData("url.full")]
    [InlineData("url.path")]
    [InlineData("server.address")]
    [InlineData("db.connection_string")]
    public void Given_A_Tag_That_Names_A_Site_Or_An_Account_It_Is_Gone(string name)
    {
        // Arrange
        using var span = new System.Diagnostics.Activity("GET");
        span.SetTag(name, "https://intranet.example/private");
        span.SetTag("http.request.method", "GET");

        // Act
        new SpanRedaction().OnEnd(span);

        // Assert
        span.TagObjects.Should().ContainSingle();
        span.GetTagItem("http.request.method").Should().Be("GET");
    }

    [Fact]
    public void Given_An_Exception_Only_Its_Type_Stays()
    {
        // Arrange
        using var span = new System.Diagnostics.Activity("crawlstone");
        var written = new ActivityTagsCollection
        {
            ["exception.type"] = "PostgresException",
            ["exception.message"] = "invalid input syntax for type integer: \"intranet.example\""
        };
        span.AddEvent(new ActivityEvent("exception", tags: written));

        // Act
        new SpanRedaction().OnEnd(span);

        // Assert
        var tags = span.Events.Single().Tags.Select(tag => $"{tag.Key}={tag.Value}");
        tags.Should().Equal("exception.type=PostgresException");
    }

    [Fact]
    public void Given_A_Failure_It_Stays_One_Without_Its_Text()
    {
        // Arrange
        using var span = new System.Diagnostics.Activity("GET");
        span.SetStatus(ActivityStatusCode.Error, "intranet.example refused the connection");

        // Act
        new SpanRedaction().OnEnd(span);

        // Assert
        span.Status.Should().Be(ActivityStatusCode.Error);
        span.StatusDescription.Should().BeNull();
    }
}
