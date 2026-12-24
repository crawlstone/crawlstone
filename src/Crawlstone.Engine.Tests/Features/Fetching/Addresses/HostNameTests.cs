using Crawlstone.Engine.Features.Fetching.Addresses;

namespace Crawlstone.Engine.Tests.Features.Fetching.Addresses;

public class HostNameTests : UnitTestBase
{
    [Theory]
    [InlineData("example.com", "example.com")]
    [InlineData("EXAMPLE.com.", "example.com")]
    [InlineData("bücher.example", "xn--bcher-kva.example")]
    [InlineData("under_score.example", "under_score.example")]
    [InlineData("0x7f.1", "127.0.0.1")]
    [InlineData("0x7f.1.", "127.0.0.1")]
    [InlineData("2130706433", "127.0.0.1")]
    [InlineData("0177.0.0.1.", "127.0.0.1")]
    [InlineData("127。0。0。1", "127.0.0.1")]
    [InlineData("[::1]", "::1")]
    [InlineData("::1", "::1")]
    [InlineData("[0:0:0:0:0:0:0:1]", "::1")]
    public void Given_A_Spelling_Of_A_Host_It_Gets_Its_One_Name(string host, string expected)
    {
        // Act
        var name = HostName.Parse(host);

        // Assert
        name.Should().NotBeNull();
        name!.Name.Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("127.0.0.1..")]
    [InlineData("user@127.0.0.1")]
    [InlineData("example.com/path")]
    [InlineData("example.com:80")]
    [InlineData("%31%32%37.0.0.1")]
    [InlineData("exa mple.com")]
    [InlineData("[::1].")]
    public void Given_Something_Else_It_Is_No_Host(string host)
    {
        // Act
        var name = HostName.Parse(host);

        // Assert
        name.Should().BeNull();
    }
}
