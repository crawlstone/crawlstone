using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.ApiKeys.Secrets;

namespace Crawlstone.Engine.Tests.ApiKeys.Secrets;

public class ApiKeySecretTests : UnitTestBase
{
    [Fact]
    public void Is_The_Prefix_43_Random_Characters_And_6_Of_Checksum()
    {
        // Act
        var secret = ApiKeySecret.Create();

        // Assert
        secret.Reveal().Should().MatchRegex("^crawlstone_[0-9A-Za-z]{49}$");
    }

    [Fact]
    public void Given_Two_Secrets_They_Differ()
    {
        // Act
        var first = ApiKeySecret.Create();
        var second = ApiKeySecret.Create();

        // Assert
        first.Reveal().Should().NotBe(second.Reveal());
    }

    [Fact]
    public void Its_Hash_Is_The_Sha_256_Of_The_Whole_Text()
    {
        // Arrange
        var secret = ApiKeySecret.Create();
        var bytes = Encoding.UTF8.GetBytes(secret.Reveal());

        // Act
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));

        // Assert
        secret.Hash.Should().Be(hash);
    }

    [Fact]
    public void Given_Its_Text_The_Same_Secret_Is_Parsed()
    {
        // Arrange
        var secret = ApiKeySecret.Create();

        // Act
        var parsed = ApiKeySecret.Parse(secret.Reveal());

        // Assert
        parsed!.Matches(secret.Hash).Should().BeTrue();
        parsed.LastFour.Should().Be(secret.Reveal()[^4..]);
    }

    [Fact]
    public void Given_Any_Single_Mistyped_Character_It_Is_No_Key()
    {
        // Arrange
        var text = ApiKeySecret.Create().Reveal();
        var mistyped = Enumerable
            .Range(0, text.Length)
            .Select(place => text[..place] + (text[place] == 'x' ? 'y' : 'x') + text[(place + 1)..]);

        // Act
        var parsed = mistyped.Select(ApiKeySecret.Parse);

        // Assert
        parsed.Should().OnlyContain(secret => secret == null);
    }

    [Theory]
    [InlineData("")]
    [InlineData("crawlstone_")]
    [InlineData("fc-0123456789abcdef0123456789abcdef")]
    [InlineData("crawlstone_0000000000000000000000000000000000000000000000000")]
    [InlineData("crawlstone_🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑🔑0")]
    public void Given_Another_Text_It_Is_No_Key(string text)
    {
        // Act
        var parsed = ApiKeySecret.Parse(text);

        // Assert
        parsed.Should().BeNull();
    }

    [Theory]
    [InlineData(" {0}")]
    [InlineData("{0} ")]
    [InlineData("{0}0")]
    public void Given_Something_Around_It_It_Is_No_Key(string format)
    {
        // Arrange
        var text = string.Format(format, ApiKeySecret.Create().Reveal());

        // Act
        var parsed = ApiKeySecret.Parse(text);

        // Assert
        parsed.Should().BeNull();
    }

    [Fact]
    public void Given_A_Result_Logged_Or_Serialized_The_Text_Stays_Inside()
    {
        // Arrange
        var secret = ApiKeySecret.Create();
        var issued = new IssuedApiKey(Guid.Empty, "Letter service", secret);

        // Act
        string[] written = [$"{secret}", $"{issued}", JsonSerializer.Serialize(issued)];

        // Assert
        written.Should().OnlyContain(text => !text.Contains(secret.Reveal()));
    }
}
