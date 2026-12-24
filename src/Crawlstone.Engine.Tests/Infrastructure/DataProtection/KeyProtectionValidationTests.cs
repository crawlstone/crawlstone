using Crawlstone.Engine.Infrastructure.DataProtection;
using Crawlstone.Engine.Tests.Infrastructure.DataProtection.Support;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Infrastructure.DataProtection;

public class KeyProtectionValidationTests : UnitTestBase
{
    [Fact]
    public void Given_Production_Without_A_Certificate_It_Fails()
    {
        // Act
        var result = Validate(Environments.Production, new KeyProtectionOptions());

        // Assert
        result.FailureMessage.Should().StartWith("Crawlstone:DataProtection:Certificate:Pkcs12 is not set");
    }

    [Fact]
    public void Given_Development_Without_A_Certificate_It_Succeeds()
    {
        // Act
        var result = Validate(Environments.Development, new KeyProtectionOptions());

        // Assert
        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Given_Production_With_A_Certificate_That_Opens_It_Succeeds()
    {
        // Arrange
        var options = OptionsWith(TestCertificates.CreatePkcs12(), TestCertificates.Password);

        // Act
        var result = Validate(Environments.Production, options);

        // Assert
        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Given_A_Wrong_Password_It_Fails_Without_Quoting_It()
    {
        // Arrange
        var options = OptionsWith(TestCertificates.CreatePkcs12(), "not-the-password");

        // Act
        var result = Validate(Environments.Production, options);

        // Assert
        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().NotContain("not-the-password");
    }

    [Fact]
    public void Given_A_Value_That_Is_No_Base64_It_Fails()
    {
        // Act
        var result = Validate(Environments.Production, OptionsWith("/run/secrets/crawlstone.pfx", password: null));

        // Assert
        result.FailureMessage.Should().Contain("no base64 PKCS#12 certificate");
    }

    [Fact]
    public void Given_A_Certificate_That_Can_Only_Sign_It_Fails()
    {
        // Arrange
        var options = OptionsWith(TestCertificates.CreateSigningPkcs12(), TestCertificates.Password);

        // Act
        var result = Validate(Environments.Production, options);

        // Assert
        result.FailureMessage.Should().Contain("no RSA key");
    }

    private static ValidateOptionsResult Validate(string environment, KeyProtectionOptions options)
    {
        var validation = new KeyProtectionValidation(new HostingEnvironment { EnvironmentName = environment });
        return validation.Validate(name: null, options);
    }

    private static KeyProtectionOptions OptionsWith(string pkcs12, string? password) =>
        new()
        {
            Certificate = new KeyCertificate
            {
                Pkcs12 = pkcs12,
                Password = password
            }
        };
}
