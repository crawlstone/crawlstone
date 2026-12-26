using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Tests.Testing.Bases;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

public class ChromeOptionsTests : UnitTestBase
{
    [Theory]
    [InlineData(null, nameof(ChromeSandbox.Auto))]
    [InlineData("auto", nameof(ChromeSandbox.Auto))]
    [InlineData("on", nameof(ChromeSandbox.On))]
    [InlineData("off", nameof(ChromeSandbox.Off))]
    public void Given_A_Word_For_The_Sandbox_It_Is_Read(string? word, string expected)
    {
        // Act
        var options = Read(word);

        // Assert
        options.Sandbox.ToString().Should().Be(expected);
    }

    [Theory]
    [InlineData("3")]
    [InlineData("yes")]
    public void Given_Another_Text_For_The_Sandbox_It_Is_Refused(string text)
    {
        // Act
        var read = () => Read(text);

        // Assert
        read.Should().Throw<OptionsValidationException>().WithMessage("*auto, on or off*");
    }

    private static ChromeOptions Read(string? sandbox)
    {
        var settings = new Dictionary<string, string?>
        {
            [ChromeOptions.SandboxKey] = sandbox
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddValidatorsFromAssemblyContaining<ChromeOptions>(includeInternalTypes: true);
        services.AddFetching();

        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<ChromeOptions>>().Value;
    }
}
