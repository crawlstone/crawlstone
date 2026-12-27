using Bunit.TestDoubles;
using Crawlstone.Accounts.SecondFactor;
using Crawlstone.Accounts.Storage;
using Crawlstone.Components.Accounts;
using Crawlstone.Tests.Accounts.Support;
using Crawlstone.Tests.Components.Accounts.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Components.Accounts;

public class AccountPageTests(LocalSignInFixture fixture) : AccountPageTestBase(fixture)
{
    private const string TurnOn = "#turn-on";

    private const string TurnOff = "#turn-off";

    private const string Password = ".password-form";

    [Fact]
    public async Task Given_The_Local_Admin_It_Offers_A_Password_And_The_Second_Factor()
    {
        // Arrange
        await CreateAdminAsync();

        // Act
        var cut = await RenderForAdminAsync();

        // Assert
        cut.Markup.Should().Contain("Change password");
        cut.Markup.Should().Contain("Ask for a code from an authenticator app at every sign-in.");
    }

    [Fact]
    public async Task Given_A_Person_Of_The_Provider_It_Leaves_Password_And_Second_Factor_To_It()
    {
        // Act
        var cut = await RenderForAsync("Federation");

        // Assert
        cut.FindAll(".account-section").Should().BeEmpty();
        cut.Markup.Should().Contain("Your provider looks after your password and two-factor sign-in.");
    }

    [Fact]
    public async Task Given_The_Apps_Code_And_The_Password_It_Turns_On_And_Shows_The_Recovery_Codes()
    {
        // Arrange
        await CreateAdminAsync();
        var cut = await RenderForAdminAsync();
        await cut.ClickAsync("Turn on");

        // Act
        await cut.TypeAsync(TurnOn, 0, CodeOf(ShownKey(cut)));
        await cut.TypeAsync(TurnOn, 1, SignIn.Password);
        await cut.SubmitAsync(TurnOn);
        await cut.WaitForStateAsync(() => cut.FindAll(".recovery-codes-value").Count > 0, Timeouts.Render);

        // Assert
        var stored = await Accounts.FindAsync(DashboardAccount.AdminId, Ct);
        var shown = cut.Find(".recovery-codes-value").TextContent.Trim().Split(' ');
        stored!.HasSecondFactor().Should().BeTrue();
        stored.RecoveryHashes.Should().Equal(shown.Select(RecoveryCodes.HashOf));
    }

    [Theory]
    [InlineData(false, true, "This code is wrong or was used already. Try the next one.")]
    [InlineData(true, false, "This isn't your password.")]
    public async Task Given_A_Wrong_Code_Or_Password_It_Stays_Off(bool isCode, bool isPassword, string error)
    {
        // Arrange
        await CreateAdminAsync();
        var cut = await RenderForAdminAsync();
        await cut.ClickAsync("Turn on");

        // Act
        await cut.TypeAsync(TurnOn, 0, isCode ? CodeOf(ShownKey(cut)) : "wrong");
        await cut.TypeAsync(TurnOn, 1, isPassword ? SignIn.Password : SignIn.Password.Updated);
        await cut.SubmitAsync(TurnOn);
        await cut.WaitForStateAsync(() => cut.Errors().Any(), Timeouts.Render);

        // Assert
        var stored = await Accounts.FindAsync(DashboardAccount.AdminId, Ct);
        stored!.HasSecondFactor().Should().BeFalse();
        cut.Errors().Should().Equal(error);
    }

    [Fact]
    public async Task Given_It_On_A_Code_Turns_It_Off_And_Reloads()
    {
        // Arrange
        var key = AuthenticatorKey.Create();
        await CreateAdminAsync();
        await Accounts.TurnOnAsync(key, Ct);
        var cut = await RenderForAdminAsync();
        await cut.ClickAsync("Turn off");

        // Act
        await cut.TypeAsync(TurnOff, 0, CodeOf(key));
        await cut.SubmitAsync(TurnOff);

        // Assert
        var navigation = Services.GetRequiredService<BunitNavigationManager>();
        navigation.History.Should().ContainSingle(entry => entry.Options.ForceLoad);
        var stored = await Accounts.FindAsync(DashboardAccount.AdminId, Ct);
        stored!.HasSecondFactor().Should().BeFalse();
        cut.Markup.Should().Contain("8 recovery codes are left.");
    }

    [Fact]
    public async Task Given_A_Wrong_Current_Password_It_Stays()
    {
        // Arrange
        await CreateAdminAsync();
        var cut = await RenderForAdminAsync();

        // Act
        await cut.TypeAsync(Password, 0, SignIn.Password.Updated);
        await cut.TypeAsync(Password, 1, SignIn.Password.Updated);
        await cut.TypeAsync(Password, 2, SignIn.Password.Updated);
        await cut.SubmitAsync(Password);
        await cut.WaitForStateAsync(() => cut.Errors().Any(), Timeouts.Render);

        // Assert
        var admin = await Accounts.CheckPasswordAsync(SignIn.Name, SignIn.Password, Ct);
        admin.Should().NotBeNull();
        cut.Errors().Should().Equal("This isn't your current password.");
    }

    private static AuthenticatorKey ShownKey(IRenderedComponent<AccountPage> cut)
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = cut
            .Find(".second-factor-key code").TextContent
            .SelectMany(letter => letters.IndexOf(letter).ToString("b5"))
            .Chunk(8);

        return new AuthenticatorKey([.. bits.Select(chunk => Convert.ToByte(new string(chunk), 2))]);
    }
}
