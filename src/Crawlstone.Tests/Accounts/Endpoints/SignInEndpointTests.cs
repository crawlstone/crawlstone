using Crawlstone.Common.Navigation;
using Crawlstone.Security.Routes;
using Crawlstone.Tests.Accounts.Support;
using Crawlstone.Tests.Security.Support;

namespace Crawlstone.Tests.Accounts.Endpoints;

public class SignInEndpointTests(LocalSignInFixture fixture) : LocalSignInTestBase(fixture)
{
    [Theory]
    [InlineData("/jobs?state=failed", "/jobs?state=failed")]
    [InlineData("//evil.example", NavEntries.Home)]
    [InlineData("https://evil.example", NavEntries.Home)]
    public async Task Given_The_Password_It_Leads_Back_To_A_Page_Of_This_Host(string returnUrl, string location)
    {
        // Arrange
        await CreateAdminAsync();

        // Act
        var answer = await SignInAsync(NewBrowser(), SignIn.Name, SignIn.Password, returnUrl);

        // Assert
        answer.Location.Should().Be(location);
    }

    [Fact]
    public async Task Given_A_Name_In_Other_Casing_It_Signs_In()
    {
        // Arrange
        await CreateAdminAsync();

        // Act
        var answer = await SignInAsync(NewBrowser(), SignIn.Name.Default.ToUpperInvariant(), SignIn.Password);

        // Assert
        answer.StatusCode.Should().Be(302);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Given_A_Wrong_Name_Or_Password_It_Doesnt_Say_Which(bool isName, bool isPassword)
    {
        // Arrange
        await CreateAdminAsync();
        var browser = NewBrowser();
        var name = isName ? SignIn.Name.Default : "mallory";
        var password = isPassword ? SignIn.Password.Default : SignIn.Password.Updated;

        // Act
        var answer = await SignInAsync(browser, name, password);
        var home = await browser.GetAsync(NavEntries.Home);

        // Assert
        home.Location.Should().Be(AnonymousRoutes.SignIn);
        answer.StatusCode.Should().Be(401);
        answer.Body.Should().Contain("The username or the password is wrong.");
    }

    [Fact]
    public async Task Given_Ten_Tries_In_A_Minute_The_Next_Is_Refused_From_The_Whole_Network()
    {
        // Arrange
        await CreateAdminAsync();
        var browser = NewBrowser();
        for (var tries = 0; tries < 10; tries++)
        {
            await SignInAsync(browser, SignIn.Name, SignIn.Password.Updated);
        }

        // Act
        var answer = await SignInAsync(NewBrowser("::2"), SignIn.Name, SignIn.Password);

        // Assert
        answer.StatusCode.Should().Be(429);
        answer.Body.Should().Contain("<h1>Too many tries</h1>");
    }

    [Fact]
    public async Task Given_Ten_Tries_From_Many_Networks_Of_One_Customer_The_Next_Is_Refused()
    {
        // Arrange
        await CreateAdminAsync();
        for (var network = 0; network < 10; network++)
        {
            await SignInAsync(BrowserIn(network), SignIn.Name, SignIn.Password.Updated);
        }

        // Act
        var answer = await SignInAsync(BrowserIn(10), SignIn.Name, SignIn.Password);

        // Assert
        answer.StatusCode.Should().Be(429);

        TestBrowser BrowserIn(int network) => new(Host, $"{SignIn.Customer}:{network}::1");
    }

    [Fact]
    public async Task Given_No_Antiforgery_Token_The_Password_Is_Not_Read()
    {
        // Arrange
        await CreateAdminAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Url(AnonymousRoutes.SignIn);
            scenario.StatusCodeShouldBe(302);
        });

        // Assert
        result.Context.Response.Headers.SetCookie.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_New_Password_The_Session_Has_Ended()
    {
        // Arrange
        await CreateAdminAsync();
        var browser = NewBrowser();
        await SignInAsync(browser, SignIn.Name, SignIn.Password);
        var before = await browser.GetAsync(NavEntries.Home);

        // Act
        var isChanged = await Accounts.ChangePasswordAsync(SignIn.Password, SignIn.Password.Updated, Ct);
        var after = await browser.GetAsync(NavEntries.Home);

        // Assert
        isChanged.Should().BeTrue();
        before.StatusCode.Should().Be(200);
        after.Location.Should().Be(AnonymousRoutes.SignIn);
    }

    [Fact]
    public async Task Given_No_Provider_Signing_Out_Ends_The_Session_Here()
    {
        // Arrange
        await CreateAdminAsync();
        var browser = NewBrowser();
        await SignInAsync(browser, SignIn.Name, SignIn.Password);

        // Act
        var answer = await browser.SignOutAsync();
        var home = await browser.GetAsync(NavEntries.Home);

        // Assert
        answer.Location.Should().Be(NavEntries.Home);
        home.Location.Should().Be(AnonymousRoutes.SignIn);
    }

    [Fact]
    public async Task Given_A_Sign_Out_The_Sessions_Of_Every_Browser_Have_Ended()
    {
        // Arrange
        await CreateAdminAsync();
        var browser = NewBrowser();
        await SignInAsync(browser, SignIn.Name, SignIn.Password);
        var other = browser.Copy();
        var before = await other.GetAsync(NavEntries.Home);

        // Act
        await browser.SignOutAsync();
        var after = await other.GetAsync(NavEntries.Home);

        // Assert
        before.StatusCode.Should().Be(200);
        after.Location.Should().Be(AnonymousRoutes.SignIn);
    }
}
