using Flint.Features.Compat;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Flint.Tests.Features.Compat;

public class PublicAddressTests
{
    // The SDK follows `next` to the scheme, host and port it was given alone
    [Theory]
    [InlineData("", "http://flint.example")]
    [InlineData("https://flint.example", "https://flint.example")]
    [InlineData("https://FLINT.example/", "https://FLINT.example")]
    [InlineData("https://flint.example:8443", "http://flint.example")]
    [InlineData("https://other.example", "http://flint.example")]
    public void Given_A_Request_The_Configured_Address_Counts_For_Its_Own_Host_Alone(string publicUrl, string expected)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("flint.example");

        // Act
        var address = AddressOf(publicUrl).For(context.Request);

        // Assert
        address.Should().Be(expected);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("https://flint.example/tools", true)]
    [InlineData("flint.example", false)]
    [InlineData("ftp://flint.example", false)]
    [InlineData("https://flint.example/?a=1", false)]
    public void Only_A_Web_Address_Can_Be_Configured(string publicUrl, bool isValid)
    {
        // Act
        var options = OptionsOf(publicUrl);

        // Assert
        options.IsValid.Should().Be(isValid);
    }

    private static PublicAddress AddressOf(string publicUrl) => new(Options.Create(OptionsOf(publicUrl)));

    private static PublicAddressOptions OptionsOf(string publicUrl) =>
        new()
        {
            PublicUrl = publicUrl
        };
}
