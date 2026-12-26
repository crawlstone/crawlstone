using Crawlstone.Security;
using Crawlstone.Security.Handlers;
using Crawlstone.Security.Options;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

namespace Crawlstone.Tests.Security.Handlers;

public class DevelopmentSignInHandlerTests : UnitTestBase
{
    [Theory]
    [InlineData("groups")]
    [InlineData("roles")]
    public async Task Given_A_Groups_Claim_The_Fake_Admin_May_Open_The_Dashboard(string claim)
    {
        // Arrange
        await using var provider = FakeAdminRegistered(claim);
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var context = new DefaultHttpContext
        {
            RequestServices = provider
        };

        // Act
        var signIn = await context.AuthenticateAsync(SignInSchemes.Development);
        var access = await authorization.AuthorizeAsync(signIn.Principal!, SignInPolicies.Dashboard);

        // Assert
        access.Succeeded.Should().BeTrue();
    }

    private static ServiceProvider FakeAdminRegistered(string claim)
    {
        var environment = new HostingEnvironment
        {
            EnvironmentName = Environments.Development
        };

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSignInPolicies();
        services.AddSingleton<IHostEnvironment>(environment);
        services
            .AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, DevelopmentSignInHandler>(
                SignInSchemes.Development, configureOptions: null);

        services.Configure<IdentityProviderOptions>(options =>
        {
            options.GroupsClaim = claim;
            options.RequiredGroup = "admins";
        });

        return services.BuildServiceProvider();
    }
}
