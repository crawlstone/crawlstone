using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

public class NavigationFailuresTests : UnitTestBase
{
    private static readonly Uri Url = new("https://shop.example/");

    [Theory]
    [InlineData("ERR_EMPTY_RESPONSE", ErrorCode.ConnectionFailed)]
    [InlineData("ERR_CONNECTION_REFUSED", ErrorCode.ConnectionFailed)]
    [InlineData("ERR_SOMETHING_NEW", ErrorCode.ConnectionFailed)]
    [InlineData("ERR_NAME_NOT_RESOLVED", ErrorCode.DnsFailed)]
    [InlineData("ERR_SSL_PROTOCOL_ERROR", ErrorCode.TlsFailed)]
    public void Given_An_Error_Of_Chrome_The_Message_Says_It_In_Words(string error, ErrorCode expected)
    {
        // Act
        var failure = NavigationFailures.Translate($"net::{error} at {Url}", Url, cause: null);

        // Assert
        failure.Error.Code.Should().Be(expected);
        failure.Error.Message.Should().Contain(Url.Host);
        failure.Error.Message.Should().NotContain("ERR_");
    }

    [Theory]
    [InlineData("ERR_TUNNEL_CONNECTION_FAILED", "https://shop.example/", true)]
    [InlineData("ERR_HTTP_RESPONSE_CODE_FAILURE", "http://shop.example/", true)]
    [InlineData("ERR_HTTP_RESPONSE_CODE_FAILURE", "https://shop.example/", false)]
    [InlineData("ERR_CONNECTION_RESET", "http://shop.example/", false)]
    public void Given_An_Error_Only_What_The_Gateway_Can_Cause_Is_Asked_Of_It(string error, string url, bool expected)
    {
        // Act
        var isOfGateway = NavigationFailures.IsOfGateway($"net::{error} at {url}", new Uri(url));

        // Assert
        isOfGateway.Should().Be(expected);
    }

    [Theory]
    [InlineData("ERR_CONTENT_LENGTH_MISMATCH", true)]
    [InlineData("ERR_CONNECTION_RESET", true)]
    [InlineData("ERR_ABORTED", false)]
    [InlineData("ERR_BLOCKED_BY_CLIENT", false)]
    [InlineData("ERR_TUNNEL_CONNECTION_FAILED", false)]
    [InlineData("ERR_PROXY_CONNECTION_FAILED", false)]
    public void Given_An_Error_Of_The_Way_To_The_Site_No_Answer_Has_Broken_Off(string error, bool expected)
    {
        // Act
        var isBrokenOff = NavigationFailures.IsBrokenOff($"net::{error} at {Url}");

        // Assert
        isBrokenOff.Should().Be(expected);
    }
}
