using System.Security.Claims;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Authorization;
using Crawlstone.Infrastructure.Authentication;
using Crawlstone.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Tests.Infrastructure.Authorization;

// Whose policy closes the endpoints that name none
public class PolicyRegistrationTests : UnitTestBase
{
    private const string Group = "admins";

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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Sign_In_Registered_Before_Or_After_Its_Fallback_Wins(bool isBefore)
    {
        // Arrange
        await using var provider = SignInRegistered(isBefore);
        var options = provider.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
        var authorization = provider.GetRequiredService<IAuthorizationService>();

        // Act
        var member = await authorization.AuthorizeAsync(PersonOf(Group), options.FallbackPolicy!);
        var stranger = await authorization.AuthorizeAsync(PersonOf("staff"), options.FallbackPolicy!);

        // Assert
        member.Succeeded.Should().BeTrue();
        stranger.Succeeded.Should().BeFalse();
        options.FallbackPolicy!.AuthenticationSchemes.Should().BeEmpty();
        options.DefaultPolicy.Should().BeSameAs(options.FallbackPolicy);
        options.GetPolicy(Policies.Api)!.AuthenticationSchemes.Should().Equal(AuthenticationSchemes.ApiKey);
    }

    private static ServiceProvider SignInRegistered(bool isBefore)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.Configure<AuthentikOptions>(authentik => authentik.RequiredGroup = Group);

        if (isBefore) services.AddSignInPolicies();
        services.AddCrawlstoneAuthorization();
        if (!isBefore) services.AddSignInPolicies();

        return services.BuildServiceProvider();
    }

    private static AuthorizationOptions KeyAloneOptions()
    {
        var services = new ServiceCollection();
        services.AddCrawlstoneAuthorization();
        using var provider = services.BuildServiceProvider();

        return provider.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
    }

    private static ClaimsPrincipal PersonOf(string group)
    {
        var claim = new Claim(IdentityClaims.Groups, group);
        return new ClaimsPrincipal(new ClaimsIdentity([claim], SignInSchemes.Session));
    }
}
