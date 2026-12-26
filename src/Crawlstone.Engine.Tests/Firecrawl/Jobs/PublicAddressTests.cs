using Crawlstone.Engine.Firecrawl.Jobs;
using Crawlstone.Engine.Firecrawl.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Firecrawl.Jobs;

public class PublicAddressTests
{
    // The SDK follows `next` to the scheme, host and port it was given alone
    [Theory]
    [InlineData("", "http://crawlstone.example")]
    [InlineData("https://crawlstone.example", "https://crawlstone.example")]
    [InlineData("https://CRAWLSTONE.example/", "https://CRAWLSTONE.example")]
    [InlineData("https://crawlstone.example:8443", "http://crawlstone.example")]
    [InlineData("https://other.example", "http://crawlstone.example")]
    public void Given_A_Request_The_Configured_Address_Counts_For_Its_Own_Host_Alone(string publicUrl, string expected)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("crawlstone.example");

        // Act
        var address = AddressOf(publicUrl).For(context.Request);

        // Assert
        address.Should().Be(expected);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("https://crawlstone.example/tools", true)]
    [InlineData("crawlstone.example", false)]
    [InlineData("ftp://crawlstone.example", false)]
    [InlineData("https://crawlstone.example/?a=1", false)]
    public void Only_A_Web_Address_Can_Be_Configured(string publicUrl, bool isValid)
    {
        // Act
        var result = new PublicAddressOptionsValidator().Validate(OptionsOf(publicUrl));

        // Assert
        result.IsValid.Should().Be(isValid);
    }

    private static PublicAddress AddressOf(string publicUrl) => new(Options.Create(OptionsOf(publicUrl)));

    private static PublicAddressOptions OptionsOf(string publicUrl) =>
        new()
        {
            PublicUrl = publicUrl
        };
}
