using Crawlstone.Engine.Infrastructure.Security.DataProtection;
using Crawlstone.Engine.Tests.Infrastructure.Security.DataProtection.Support;
using FluentValidation.Results;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.DataProtection;

public class KeyProtectionOptionsValidatorTests : UnitTestBase
{
    [Fact]
    public void Given_Production_Without_A_Key_It_Fails()
    {
        // Act
        var result = Validate(Environments.Production, new KeyProtectionOptions());

        // Assert
        result.ToString().Should().StartWith("Encryption:Key is not set");
    }

    [Fact]
    public void Given_Development_Without_A_Key_It_Succeeds()
    {
        // Act
        var result = Validate(Environments.Development, new KeyProtectionOptions());

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Given_Production_With_A_Key_It_Succeeds()
    {
        // Arrange
        var options = new KeyProtectionOptions
        {
            Key = "a-random-text-of-at-least-32-characters"
        };

        // Act
        var result = Validate(Environments.Production, options);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Given_A_Short_Key_It_Fails_Without_Quoting_It()
    {
        // Arrange
        var options = new KeyProtectionOptions
        {
            Key = "not-long-enough"
        };

        // Act
        var result = Validate(Environments.Production, options);

        // Assert
        result.ToString().Should().Contain("at least 32 characters");
        result.ToString().Should().NotContain("not-long-enough");
    }

    [Fact]
    public void Given_Production_With_A_Certificate_That_Opens_It_Succeeds()
    {
        // Arrange
        var options = OptionsWith(TestCertificates.CreatePkcs12(), TestCertificates.Password);

        // Act
        var result = Validate(Environments.Production, options);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Given_A_Wrong_Password_It_Fails_Without_Quoting_It()
    {
        // Arrange
        var options = OptionsWith(TestCertificates.CreatePkcs12(), "not-the-password");

        // Act
        var result = Validate(Environments.Production, options);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ToString().Should().NotContain("not-the-password");
    }

    [Fact]
    public void Given_A_Value_That_Is_No_Base64_It_Fails()
    {
        // Act
        var result = Validate(Environments.Production, OptionsWith("/run/secrets/crawlstone.pfx", password: null));

        // Assert
        result.ToString().Should().Contain("no base64 PKCS#12 certificate");
    }

    [Fact]
    public void Given_A_Certificate_That_Can_Only_Sign_It_Fails()
    {
        // Arrange
        var options = OptionsWith(TestCertificates.CreateSigningPkcs12(), TestCertificates.Password);

        // Act
        var result = Validate(Environments.Production, options);

        // Assert
        result.ToString().Should().Contain("no RSA key");
    }

    [Fact]
    public void Given_Certificates_That_Can_Not_Work_Each_Is_Named_By_Its_Setting()
    {
        // Arrange
        var options = new KeyProtectionOptions
        {
            LostCertificates = [new('A', 40), "short"],
            PreviousCertificates = [new KeyCertificate()]
        };

        // Act
        var result = Validate(Environments.Development, options);

        // Assert
        result.Errors.Should().HaveCount(2);
        result.ToString().Should().Contain("Encryption:PreviousCertificates:0: ");
        result.ToString().Should().Contain("Encryption:LostCertificates:1 must be");
    }

    private static ValidationResult Validate(string environment, KeyProtectionOptions options)
    {
        var validator = new KeyProtectionOptionsValidator(new HostingEnvironment { EnvironmentName = environment });
        return validator.Validate(options);
    }

    private static KeyProtectionOptions OptionsWith(string pkcs12, string? password) =>
        new()
        {
            Certificate = pkcs12,
            CertificatePassword = password
        };
}
