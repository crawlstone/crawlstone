using Flint.Features.Fetching.Browsing;
using Flint.Infrastructure.Errors;

namespace Flint.Tests.Features.Fetching.Browsing;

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
        failure.Error.Message.Should().Contain(Url.Host).And.NotContain("ERR_");
    }
}
