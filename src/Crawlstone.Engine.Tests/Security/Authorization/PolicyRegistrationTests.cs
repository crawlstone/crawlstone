using Crawlstone.Engine.Security;
using Crawlstone.Engine.Security.Authentication;
using Crawlstone.Engine.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Security.Authorization;

// Whose policy closes the endpoints that name none
public class PolicyRegistrationTests : UnitTestBase
{
    [Fact]
    public void Given_No_Sign_In_A_Key_Is_The_Default_And_The_Fallback()
    {
        // Act
        var options = KeyAloneOptions();

        // Assert
        options.DefaultPolicy.AuthenticationSchemes.Should().Equal(AuthenticationSchemes.ApiKey);
        options.FallbackPolicy.Should().BeSameAs(options.DefaultPolicy);
        options.GetPolicy(Policies.Api).Should().BeSameAs(options.DefaultPolicy);
    }

    private static AuthorizationOptions KeyAloneOptions()
    {
        var services = new ServiceCollection();
        services.AddCrawlstoneAuthorization();
        using var provider = services.BuildServiceProvider();

        return provider.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
    }
}
