using Crawlstone.Security.Accounts;
using Crawlstone.Tests.Security.Support;
using JasperFx;

namespace Crawlstone.Tests.Security.Accounts;

public class DashboardAccountsTests(LocalSignInFixture fixture) : LocalSignInTestBase(fixture)
{
    [Fact]
    public async Task Stores_Neither_The_Password_Nor_The_Key_Nor_A_Recovery_Code_In_Clear()
    {
        // Arrange
        var (key, codes) = await CreateAdminWithSecondFactorAsync();

        // Act
        var stored = await Accounts.FindAsync(DashboardAccount.AdminId, Ct);

        // Assert
        var text = stored!.ToString() + string.Join(' ', stored.RecoveryHashes);
        text.Should().NotContain(codes[0]);
        text.Should().NotContain(SignIn.Password);
        text.Should().NotContain(key.Text);
        text.Should().NotContain(Convert.ToBase64String(key.ToArray()));
    }

    [Fact]
    public async Task Given_Guesses_Sent_Together_Each_Of_Them_Counts()
    {
        // Arrange
        await CreateAdminWithSecondFactorAsync();
        var guesses = Enumerable.Range(0, 20).Select(_ => Accounts.CheckCodeAsync(DashboardAccount.AdminId, "wrong", Ct));

        // Act
        var outcomes = await Task.WhenAll(guesses);

        // Assert
        outcomes.Count(outcome => outcome is CodeOutcome.Wrong).Should().Be(5);
        outcomes.Count(outcome => outcome is CodeOutcome.Locked).Should().Be(15);
    }

    [Fact]
    public async Task Given_A_Wrong_Code_The_Second_Factor_Stays_On()
    {
        // Arrange
        await CreateAdminWithSecondFactorAsync();

        // Act
        var outcome = await Accounts.TurnOffAsync(DashboardAccount.AdminId, "wrong", Ct);
        var stored = await Accounts.FindAsync(DashboardAccount.AdminId, Ct);

        // Assert
        outcome.Should().Be(CodeOutcome.Wrong);
        stored!.HasSecondFactor().Should().BeTrue();
    }

    [Fact]
    public async Task Given_It_On_Already_Turning_It_On_Changes_Nothing()
    {
        // Arrange
        await CreateAdminWithSecondFactorAsync();
        var before = await Accounts.FindAsync(DashboardAccount.AdminId, Ct);

        // Act
        var codes = await Accounts.TurnOnAsync(DashboardAccount.AdminId, AuthenticatorKey.Create(), Ct);
        var after = await Accounts.FindAsync(DashboardAccount.AdminId, Ct);

        // Assert
        codes.Should().BeNull();
        after.Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Given_A_Reset_The_New_Password_Is_Enough()
    {
        // Arrange
        await CreateAdminWithSecondFactorAsync();

        // Act
        var (name, password) = await Accounts.ResetAsync(Ct);
        var admin = await Accounts.CheckPasswordAsync(name, password, Ct);
        var former = await Accounts.CheckPasswordAsync(name, SignIn.Password, Ct);

        // Assert
        former.Should().BeNull();
        name.Should().Be(SignIn.Name);
        admin!.HasSecondFactor().Should().BeFalse();
    }

    // The command runs in a process of its own, beside a Crawlstone that changes the account
    [Fact]
    public async Task Given_A_Reset_Meanwhile_An_Older_Change_Fails_Instead_Of_Undoing_It()
    {
        // Arrange
        await CreateAdminAsync();
        await using var session = NewSession();
        var older = await session.LoadAsync<DashboardAccount>(DashboardAccount.AdminId, Ct);
        var (name, password) = await Accounts.ResetAsync(Ct);
        session.Store(older! with { WrongCodes = 1 });

        // Act
        var saving = () => session.SaveChangesAsync(Ct);

        // Assert
        await saving.Should().ThrowAsync<ConcurrencyException>();
        var admin = await Accounts.CheckPasswordAsync(name, password, Ct);
        admin.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_No_Admin_A_Reset_Makes_One_And_Frees_The_People_Of_The_Provider()
    {
        // Arrange
        await Accounts.FindOrCreateAsync("oidc-1", SignIn.Name, Ct);
        await Accounts.TurnOnAsync("oidc-1", AuthenticatorKey.Create(), Ct);

        // Act
        var (name, password) = await Accounts.ResetAsync(Ct);
        var admin = await Accounts.CheckPasswordAsync(name, password, Ct);
        var person = await Accounts.FindAsync("oidc-1", Ct);

        // Assert
        admin.Should().NotBeNull();
        person!.HasSecondFactor().Should().BeFalse();
    }
}
