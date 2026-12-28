using System.Security.Claims;
using Crawlstone.Engine.Infrastructure.Security;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Security;
using Crawlstone.Security.Options;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Tests.Security;

// The dashboard's sign-in closes the endpoints that name none, beside the Engine's key
public class PolicyRegistrationTests : UnitTestBase
{
    private const string Group = "admins";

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

    [Fact]
    public async Task Given_The_Local_Admin_The_Dashboard_Opens_Without_A_Group()
    {
        // Arrange
        await using var provider = SignInRegistered(isBefore: true);
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var admin = new ClaimsPrincipal(new ClaimsIdentity([], SignInSchemes.LocalAdmin));

        // Act
        var result = await authorization.AuthorizeAsync(admin, SignInPolicies.Dashboard);

        // Assert
        result.Succeeded.Should().BeTrue();
    }

    private static ServiceProvider SignInRegistered(bool isBefore)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.Configure<IdentityProviderOptions>(provider => provider.RequiredGroup = Group);

        if (isBefore) services.AddSignInPolicies();
        services.AddCrawlstoneAuthorization();
        if (!isBefore) services.AddSignInPolicies();

        return services.BuildServiceProvider();
    }

    private static ClaimsPrincipal PersonOf(string group)
    {
        var claim = new Claim(IdentityClaims.Groups, group);
        return new ClaimsPrincipal(new ClaimsIdentity([claim], SignInSchemes.Session));
    }
}
