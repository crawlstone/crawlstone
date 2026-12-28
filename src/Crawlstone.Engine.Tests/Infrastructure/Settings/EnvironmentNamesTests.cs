using Crawlstone.Engine.Infrastructure.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Memory;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings;

public class EnvironmentNamesTests : UnitTestBase
{
    [Theory]
    [InlineData("OIDC_AUTHORITY", "Oidc:Authority")]
    [InlineData("BROWSER_MAX_PAGES", "Browser:MaxPages")]
    [InlineData("SEARCH_ORDER_0", "Search:Order:0")]
    [InlineData("WEBHOOKS_SECRET_PER_KEY", "Webhooks:SecretPerKey")]
    [InlineData("SERVER_TRUSTED_NETWORKS_12", "Server:TrustedNetworks:12")]
    [InlineData("ENCRYPTION_PREVIOUS_CERTIFICATES_0_PKCS12", "Encryption:PreviousCertificates:0:Pkcs12")]
    [InlineData("Browser__MaxPages", "Browser:MaxPages")]
    [InlineData("Logging__LogLevel__Default", "Logging:LogLevel:Default")]
    [InlineData("PATH", "Path")]
    public void A_Variable_Names_Its_Key(string variable, string key)
    {
        // Act
        var named = EnvironmentNames.KeyOf(variable);

        // Assert
        named.Should().BeEquivalentTo(key);
    }

    [Fact]
    public void Given_Both_Forms_The_One_Of_DotNet_Wins()
    {
        // Arrange
        Environment.SetEnvironmentVariable("ENVIRONMENTNAMESTEST_BOTH_FORMS", "short");
        Environment.SetEnvironmentVariable("ENVIRONMENTNAMESTEST_ONLY_SHORT", "short");
        Environment.SetEnvironmentVariable("EnvironmentNamesTest__BothForms", "standard");

        // Act
        var builder = WebApplication.CreateBuilder().AddEnvironmentNames();

        // Assert
        builder.Configuration["EnvironmentNamesTest:BothForms"].Should().Be("standard");
        builder.Configuration["EnvironmentNamesTest:OnlyShort"].Should().Be("short");
    }

    [Fact]
    public void Given_A_Value_In_A_File_The_Short_Name_Wins()
    {
        // Arrange
        var file = new MemoryConfigurationSource
        {
            InitialData = [new("EnvironmentNamesTest:OverFile", "")]
        };

        Environment.SetEnvironmentVariable("ENVIRONMENTNAMESTEST_OVER_FILE", "short");
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Insert(0, file);

        // Act
        builder.AddEnvironmentNames();

        // Assert
        builder.Configuration["EnvironmentNamesTest:OverFile"].Should().Be("short");
    }

    [Fact]
    public void Given_A_Host_That_Reads_No_Environment_It_Stays_So()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();

        // Act
        builder.AddEnvironmentNames();

        // Assert
        builder.Configuration.Sources.Should().BeEmpty();
    }
}
