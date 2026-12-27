using System.Text;
using Crawlstone.Accounts.SecondFactor;

namespace Crawlstone.Tests.Accounts.SecondFactor;

public class AuthenticatorKeyTests : UnitTestBase
{
    // The key of the test vectors in RFC 6238, appendix B
    private static readonly AuthenticatorKey Key = new(Encoding.ASCII.GetBytes("12345678901234567890"));

    // Its last six of eight digits
    [Theory]
    [InlineData(59, "287082")]
    [InlineData(1_111_111_109, "081804")]
    [InlineData(1_111_111_111, "050471")]
    [InlineData(1_234_567_890, "005924")]
    [InlineData(2_000_000_000, "279037")]
    [InlineData(20_000_000_000, "353130")]
    public void Makes_The_Codes_Of_The_Standard(long seconds, string code)
    {
        // Act
        var made = Key.CodeAt(DateTimeOffset.FromUnixTimeSeconds(seconds));

        // Assert
        made.Should().Be(code);
    }

    [Theory]
    [InlineData(-60, false)]
    [InlineData(-30, true)]
    [InlineData(0, true)]
    [InlineData(30, true)]
    [InlineData(60, false)]
    public void Given_A_Clock_That_Is_Off_One_Step_Is_Forgiven(int seconds, bool isTaken)
    {
        // Arrange
        var now = DateTimeOffset.FromUnixTimeSeconds(1_234_567_890);
        var code = Key.CodeAt(now.AddSeconds(seconds));

        // Act
        var step = Key.StepOf(code, now);

        // Assert
        step.HasValue.Should().Be(isTaken);
    }

    [Fact]
    public void Gives_An_App_The_Key_In_Base32()
    {
        // Act
        var address = Key.AddressFor("Anna Gruber");

        // Assert
        address.Should().Be(
            "otpauth://totp/Crawlstone:Anna%20Gruber?secret=GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ&issuer=Crawlstone");
    }
}
