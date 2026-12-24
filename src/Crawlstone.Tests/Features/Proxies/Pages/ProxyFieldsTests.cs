using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Features.Proxies.Pages;

namespace Crawlstone.Tests.Features.Proxies.Pages;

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

        // Act
        fields.Follow(Before, Now);

        // Assert
        fields.Host.Should().Be("typed.example");
        fields.Port.Should().Be("none");
        fields.User.Should().BeEmpty();
        fields.Country.Should().Be("AT");
    }

    [Fact]
    public void Given_Somebody_Who_Set_What_Was_Entered_Here_Too_The_Next_Change_Leaves_It()
    {
        // Arrange
        var fields = ProxyFields.Of(Before);
        fields.Host = Now.Host;
        fields.Follow(Before, Now);

        // Act
        fields.Follow(Now, Before);

        // Assert
        fields.Host.Should().Be(Now.Host);
    }

    [Fact]
    public void Given_A_Password_Entered_It_Stays_With_The_Address_And_User_It_Was_Entered_For()
    {
        // Arrange
        var fields = ProxyFields.Of(Before);
        fields.Password = "typed-word";
        var expected = Before.Key;

        // Act
        fields.Follow(Before, Now);

        // Assert
        var entered = fields.Entered();
        entered.Key.Should().Be(expected);
        entered.Scheme.Should().Be(Before.Scheme);
        entered.Password.Should().Be("typed-word");
        entered.Country.Should().Be("AT");
    }
}
