using System.Diagnostics;
using Flint.Infrastructure.Telemetry;
using Flint.Tests.Features.Proxies.Support;

namespace Flint.Tests.Infrastructure.Telemetry;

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
        using var span = new Activity("GET");
        span.SetTag(name, "https://intranet.example/private");
        span.SetTag("http.request.method", "GET");

        // Act
        new SpanRedaction().OnEnd(span);

        // Assert
        span.TagObjects.Should().ContainSingle();
        span.GetTagItem("http.request.method").Should().Be("GET");
    }

    [Fact]
    public async Task Given_A_Request_That_Fails_Its_Exception_Names_No_Host()
    {
        // Arrange
        using var redaction = new SpanRedaction();
        using var spans = new SpanRecorder();
        using var client = new HttpClient(new SocketsHttpHandler { ConnectCallback = Refuse });

        // Act
        await Record.ExceptionAsync(() => client.GetAsync("http://intranet.example/", Ct));

        // Assert
        spans.Text.Should().Contain("exception.type=");
        spans.Text.Should().NotContain("(intranet.example");

        static ValueTask<Stream> Refuse(SocketsHttpConnectionContext context, CancellationToken cancellationToken) =>
            throw new IOException("No way to (intranet.example:80)");
    }

    [Fact]
    public void Given_A_Failure_It_Stays_One_Without_Its_Text()
    {
        // Arrange
        using var span = new Activity("GET");
        span.SetStatus(ActivityStatusCode.Error, "intranet.example refused the connection");

        // Act
        new SpanRedaction().OnEnd(span);

        // Assert
        span.Status.Should().Be(ActivityStatusCode.Error);
        span.StatusDescription.Should().BeNull();
    }
}
