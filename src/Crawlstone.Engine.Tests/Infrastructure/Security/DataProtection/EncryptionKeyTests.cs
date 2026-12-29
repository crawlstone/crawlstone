using System.Security.Cryptography;
using System.Xml.Linq;
using Crawlstone.Engine.Infrastructure.Security.DataProtection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.DataProtection;

public class EncryptionKeyTests : UnitTestBase
{
    private const string Text = "a-random-text-of-at-least-32-characters";

    private static readonly XElement Plain = new("key", new XElement("value", "the-secret"));

    private readonly EncryptionKey _key = new(Text);

    [Fact]
    public void Decrypts_What_It_Encrypted()
    {
        // Act
        var encrypted = _key.Encrypt(Plain);
        var decrypted = new EncryptionKey($" {Text}\n").Decrypt(encrypted);

        // Assert
        encrypted.ToString().Should().NotContain("the-secret");
        decrypted.Should().BeEquivalentTo(Plain);
    }

    [Fact]
    public void Given_The_Same_Element_Twice_Each_Is_Encrypted_Differently()
    {
        // Act
        var first = _key.Encrypt(Plain);
        var second = _key.Encrypt(Plain);

        // Assert
        first.Value.Should().NotBe(second.Value);
    }

    [Fact]
    public void Given_Another_Key_It_Has_Another_Id_And_Decrypts_Nothing()
    {
        // Arrange
        var other = new EncryptionKey(Text + "!");
        var encrypted = _key.Encrypt(Plain);

        // Act
        var decrypt = () => other.Decrypt(encrypted);

        // Assert
        other.Id.Should().NotBe(_key.Id);
        decrypt.Should().Throw<CryptographicException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("AAAA")]
    public void Given_A_Text_That_Is_Cut_Off_It_Throws(string value)
    {
        // Arrange
        var encrypted = _key.Encrypt(Plain);
        encrypted.Value = value;

        // Act
        var decrypt = () => _key.Decrypt(encrypted);

        // Assert
        decrypt.Should().Throw<CryptographicException>();
    }
}
