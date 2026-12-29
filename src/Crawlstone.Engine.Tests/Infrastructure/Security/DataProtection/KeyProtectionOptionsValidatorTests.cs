using Crawlstone.Engine.Infrastructure.Security.DataProtection;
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
    public void Given_Previous_And_Lost_Keys_That_Can_Not_Work_Each_Is_Named_By_Its_Setting()
    {
        // Arrange
        var options = new KeyProtectionOptions
        {
            PreviousKeys = ["short"],
            LostKeys = [new('a', 16), "short"]
        };

        // Act
        var result = Validate(Environments.Development, options);

        // Assert
        result.Errors.Should().HaveCount(2);
        result.ToString().Should().Contain("Encryption:PreviousKeys:0 must be");
        result.ToString().Should().Contain("Encryption:LostKeys:1 must be");
    }

    private static ValidationResult Validate(string environment, KeyProtectionOptions options)
    {
        var validator = new KeyProtectionOptionsValidator(new HostingEnvironment { EnvironmentName = environment });
        return validator.Validate(options);
    }
}
