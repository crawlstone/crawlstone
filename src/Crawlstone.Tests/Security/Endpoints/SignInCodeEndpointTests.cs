using Crawlstone.Common.Navigation;
using Crawlstone.Security.Routes;
using Crawlstone.Tests.Security.Support;

namespace Crawlstone.Tests.Security.Endpoints;

public class SignInCodeEndpointTests(LocalSignInFixture fixture) : LocalSignInTestBase(fixture)
{
    [Fact]
    public async Task Given_Only_The_Password_No_Page_Opens()
    {
        // Arrange
        await CreateAdminWithSecondFactorAsync();
        var browser = NewBrowser();

        // Act
        var answer = await SignInAsync(browser, SignIn.Name, SignIn.Password);
        var home = await browser.GetAsync(NavEntries.Home);

        // Assert
        home.Location.Should().Be(AnonymousRoutes.SignIn);
        answer.Location.Should().Be(AnonymousRoutes.SignInCode);
    }

    [Fact]
    public async Task Given_A_Right_Code_The_Page_Asked_For_Opens()
    {
        // Arrange
        var (key, _) = await CreateAdminWithSecondFactorAsync();
        var browser = NewBrowser();
        await SignInAsync(browser, SignIn.Name, SignIn.Password, "/jobs");

        // Act
        var answer = await EnterCodeAsync(browser, key.CodeAt(Fixture.Clock.GetUtcNow()));
        var jobs = await browser.GetAsync("/jobs");

        // Assert
        jobs.StatusCode.Should().Be(200);
        answer.Location.Should().Be("/jobs");
    }

    // The first step's cookie lives for minutes, and the session must not end with it
    [Fact]
    public async Task Given_A_Right_Code_The_Session_Lasts_For_Hours()
    {
        // Arrange
        var (key, _) = await CreateAdminWithSecondFactorAsync();
        var browser = NewBrowser();
        await SignInAsync(browser, SignIn.Name, SignIn.Password);
        await EnterCodeAsync(browser, key.CodeAt(Fixture.Clock.GetUtcNow()));

        // Act
        Fixture.Clock.Advance(TimeSpan.FromHours(11));
        var home = await browser.GetAsync(NavEntries.Home);

        // Assert
        home.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Used_Code_It_Doesnt_Count_Again()
    {
        // Arrange
        var (key, _) = await CreateAdminWithSecondFactorAsync();
        var code = key.CodeAt(Fixture.Clock.GetUtcNow());
        var browser = NewBrowser();
        await SignInAsync(browser, SignIn.Name, SignIn.Password);
        var other = browser.Copy();
        await EnterCodeAsync(browser, code);

        // Act
        var answer = await EnterCodeAsync(other, code);

        // Assert
        answer.StatusCode.Should().Be(401);
        answer.Body.Should().Contain("was used already");
    }

    [Fact]
    public async Task Given_A_Recovery_Code_It_Counts_Once()
    {
        // Arrange
        var (_, codes) = await CreateAdminWithSecondFactorAsync();
        var browser = NewBrowser();
        await SignInAsync(browser, SignIn.Name, SignIn.Password);
        var other = browser.Copy();

        // Act
        var first = await EnterCodeAsync(browser, codes[0]);
        var second = await EnterCodeAsync(other, codes[0]);

        // Assert
        first.StatusCode.Should().Be(302);
        second.StatusCode.Should().Be(401);
    }

    [Fact]
    public async Task Given_Five_Wrong_Codes_A_Right_One_Waits_15_Minutes()
    {
        // Arrange
        var (key, _) = await CreateAdminWithSecondFactorAsync();
        var browser = NewBrowser();
        await SignInAsync(browser, SignIn.Name, SignIn.Password);
        for (var tries = 0; tries < 5; tries++)
        {
            await EnterCodeAsync(browser, "wrong");
        }

        // Act
        var locked = await EnterCodeAsync(browser, key.CodeAt(Fixture.Clock.GetUtcNow()));

        Fixture.Clock.Advance(TimeSpan.FromMinutes(15));
        await SignInAsync(browser, SignIn.Name, SignIn.Password);
        var later = await EnterCodeAsync(browser, key.CodeAt(Fixture.Clock.GetUtcNow()));

        // Assert
        locked.StatusCode.Should().Be(401);
        locked.Body.Should().Contain("Too many codes were wrong.");
        later.StatusCode.Should().Be(302);
    }

    [Fact]
    public async Task Given_A_New_Password_Since_The_First_Step_It_Starts_Over()
    {
        // Arrange
        await CreateAdminWithSecondFactorAsync();
        var browser = NewBrowser();
        await SignInAsync(browser, SignIn.Name, SignIn.Password);
        await Accounts.ChangePasswordAsync(SignIn.Password, SignIn.Password.Updated, Ct);

        // Act
        var answer = await browser.GetAsync(AnonymousRoutes.SignInCode);

        // Assert
        answer.Location.Should().Be(AnonymousRoutes.SignIn);
    }

    [Fact]
    public async Task Given_Nobody_Who_Passed_The_First_Step_It_Leads_To_The_Sign_In()
    {
        // Arrange
        await CreateAdminWithSecondFactorAsync();

        // Act
        var answer = await NewBrowser().GetAsync(AnonymousRoutes.SignInCode);

        // Assert
        answer.Location.Should().Be(AnonymousRoutes.SignIn);
    }
}
