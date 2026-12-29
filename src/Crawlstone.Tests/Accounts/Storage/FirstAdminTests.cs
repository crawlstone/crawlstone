using Crawlstone.Accounts.Options;
using Crawlstone.Accounts.Storage;
using Crawlstone.Security.Routes;
using Crawlstone.Tests.Accounts.Support;
using Microsoft.Extensions.Logging.Abstractions;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Crawlstone.Tests.Accounts.Storage;

public class FirstAdminTests(LocalSignInFixture fixture) : LocalSignInTestBase(fixture)
{
    [Fact]
    public async Task Makes_The_Admin_And_Closes_The_Setup()
    {
        // Act
        await StartAsync(SignIn.Name, SignIn.Password);

        // Assert
        var admin = await Accounts.CheckPasswordAsync(SignIn.Name, SignIn.Password, Ct);
        admin.Should().NotBeNull();

        var setup = await NewBrowser().GetAsync(AnonymousRoutes.Setup);
        setup.Location.Should().Be(AnonymousRoutes.SignIn);
    }

    [Fact]
    public async Task Given_An_Admin_Changes_Nothing()
    {
        // Arrange
        var admin = await CreateAdminAsync();

        // Act
        await StartAsync("somebody-else", "another-long-password");

        // Assert
        var stored = await Accounts.FindAsync(DashboardAccount.AdminId, Ct);
        stored!.Name.Should().Be(admin.Name);
        stored.Stamp.Should().Be(admin.Stamp);
    }

    [Fact]
    public async Task Given_No_Password_Makes_Nobody()
    {
        // Act
        await StartAsync(SignIn.Name, password: "");

        // Assert
        var hasAny = await Accounts.HasAnyAsync(Ct);
        hasAny.Should().BeFalse();
    }

    private async Task StartAsync(string name, string password)
    {
        var options = new FirstAdminOptions
        {
            Username = name,
            Password = password
        };

        var first = new FirstAdmin(Accounts, MsOptions.Create(options), NullLogger<FirstAdmin>.Instance);
        await first.StartAsync(Ct);
    }
}
