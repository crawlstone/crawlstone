using Flint.Features.Proxies;
using Flint.Features.Proxies.Pages;

namespace Flint.Tests.Features.Proxies.Pages;

public class ProxyFieldsTests : UnitTestBase
{
    private static readonly ProxyEndpoint Before = new(
        Guid.Empty, "One", ProxyScheme.Http, "one.example", 8080, "anna", "ciphertext", null, null, true,
        DateTimeOffset.UnixEpoch);

    private static readonly ProxyEndpoint Now = new(
        Guid.Empty, "Two", ProxyScheme.Socks5, "two.example", 1080, "bert", "ciphertext", "AT", "Theirs", true,
        DateTimeOffset.UnixEpoch);

    [Fact]
    public void Given_Untouched_Fields_All_Of_Them_Follow()
    {
        // Arrange
        var fields = ProxyFields.Of(Before);
        fields.Note = "";
        var expected = ProxyFields.Of(Now).Entered();

        // Act
        fields.Follow(Before, Now);

        // Assert
        fields.Entered().Should().Be(expected);
    }

    [Fact]
    public void Given_Touched_Fields_What_Was_Entered_Stays()
    {
        // Arrange
        var fields = ProxyFields.Of(Before);
        fields.Host = "typed.example";
        fields.Port = "none";
        fields.User = "";
        fields.Password = "typed-word";

        // Act
        fields.Follow(Before, Now);

        // Assert
        fields.Host.Should().Be("typed.example");
        fields.Port.Should().Be("none");
        fields.User.Should().BeEmpty();
        fields.Password.Should().Be("typed-word");
        fields.Country.Should().Be("AT");
    }
}
