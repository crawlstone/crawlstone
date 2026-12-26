using Crawlstone.Common.Navigation;
using Crawlstone.Security.Accounts;
using Crawlstone.Security.Routes;
using Crawlstone.Tests.Security.Support;

namespace Crawlstone.Tests.Security.Endpoints;

public class SetupEndpointTests(LocalSignInFixture fixture) : LocalSignInTestBase(fixture)
{
    [Fact]
    public async Task Given_A_New_Crawlstone_The_Sign_In_Leads_To_The_Setup()
    {
        // Act
        var answer = await NewBrowser().GetAsync(AnonymousRoutes.SignIn);

        // Assert
        answer.Location.Should().Be(AnonymousRoutes.Setup);
    }

    [Fact]
    public async Task Creates_The_Admin_And_Signs_Them_In()
    {
        // Arrange
        var browser = NewBrowser();

        // Act
        var answer = await SetUpAsync(browser, SignIn.Name, SignIn.Password, SignIn.Password);
        var home = await browser.GetAsync(NavEntries.Home);

        // Assert
        home.StatusCode.Should().Be(200);
        answer.Location.Should().Be(NavEntries.Home);
    }

    [Fact]
    public async Task Given_Wrong_Fields_It_Names_Them_And_Creates_Nobody()
    {
        // Act
        var answer = await SetUpAsync(NewBrowser(), SignIn.Name.Invalid, SignIn.Password.Invalid, "other");
        var hasAny = await Accounts.HasAnyAsync(Ct);

        // Assert
        hasAny.Should().BeFalse();
        answer.StatusCode.Should().Be(400);
        answer.Body.Should().Contain("Enter a username.");
        answer.Body.Should().Contain("Use at least 12 characters.");
        answer.Body.Should().Contain("The passwords differ.");
        answer.Body.Should().NotContain(SignIn.Password.Invalid);
    }

    [Fact]
    public async Task Given_An_Admin_Nobody_Else_Can_Set_It_Up()
    {
        // Arrange
        var browser = NewBrowser();
        await browser.GetAsync(AnonymousRoutes.Setup);
        await CreateAdminAsync();

        // Act
        var page = await browser.GetAsync(AnonymousRoutes.Setup);
        var second = await Accounts.CreateAdminAsync("mallory", SignIn.Password.Updated, Ct);

        // Assert
        second.Should().BeNull();
        page.Location.Should().Be(AnonymousRoutes.SignIn);
    }

    // As after a deployment that lost the provider's settings
    [Fact]
    public async Task Given_Only_A_Person_Of_A_Provider_It_Stays_Closed()
    {
        // Arrange
        await Accounts.FindOrCreateAsync("oidc-1", SignIn.Name, Ct);

        // Act
        var answer = await NewBrowser().GetAsync(AnonymousRoutes.Setup);

        // Assert
        answer.Location.Should().Be(AnonymousRoutes.SignIn);
    }

    [Fact]
    public async Task Given_Two_At_The_Same_Moment_One_Admin_Is_Created()
    {
        // Act
        var created = await Task.WhenAll(
            Accounts.CreateAdminAsync(SignIn.Name, SignIn.Password, Ct),
            Accounts.CreateAdminAsync(SignIn.Name, SignIn.Password.Updated, Ct));

        // Assert
        created.OfType<DashboardAccount>().Should().ContainSingle();
    }
}
