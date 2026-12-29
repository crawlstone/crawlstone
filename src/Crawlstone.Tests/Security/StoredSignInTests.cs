using Crawlstone.Common.Navigation;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Security.Options;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Crawlstone.Tests.Security.Support;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Tests.Security;

// The sign-in follows what the dashboard stores while the app runs
[Collection(nameof(ProductionTestCollection))]
public class StoredSignInTests(ProductionFixture fixture) : TestBase(fixture), IAsyncDisposable
{
    private readonly ProductionFixture _fixture = fixture;

    private static readonly Caller Administrator = new(CallerKind.User, null, "Anna Gruber");

    private ISettingsEditor Editor => Host.Services.GetRequiredService<ISettingsEditor>();

    private OpenIdConnectOptions Provider => ProviderOf(Host);

    [Fact]
    public async Task Given_A_New_Provider_The_Next_Sign_In_Goes_To_It()
    {
        // Arrange
        var before = Provider.Authority;

        // Act
        var result = await SaveAsync(new Dictionary<string, string?>
        {
            [nameof(IdentityProviderOptions.Authority)] = "https://other.example/crawlstone",
            [nameof(IdentityProviderOptions.ClientId)] = "other-client",
            [nameof(IdentityProviderOptions.ClientSecret)] = "other-secret"
        });

        // Assert
        var page = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(AnonymousRoutes.SignInProvider);
            scenario.StatusCodeShouldBe(302);
        });

        before.Should().Be("https://identity.example/crawlstone");
        result.Outcome.Should().Be(SettingOutcome.Saved);
        Provider.Authority.Should().Be("https://other.example/crawlstone");
        Provider.ClientSecret.Should().Be("other-secret");
        page.Context.Response.Headers.Location.ToString().Should().Contain("client_id=other-client");
    }

    [Fact]
    public async Task Given_A_New_Group_A_Session_Counts_By_It_At_Once()
    {
        // Act
        await SaveAsync(new Dictionary<string, string?>
        {
            [nameof(IdentityProviderOptions.RequiredGroup)] = "operators"
        });

        // Assert
        var member = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(NavEntries.Home);
            scenario.SignedInWith(Fixture, "operators");
        });
        var former = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(NavEntries.Home);
            scenario.SignedInWith(Fixture, ProductionFixture.RequiredGroup);
            scenario.StatusCodeShouldBe(302);
        });

        member.Context.Response.StatusCode.Should().Be(200);
        former.Context.Response.Headers.Location.ToString().Should().Be(AnonymousRoutes.AccessDenied);
    }

    [Fact]
    public async Task Given_A_New_Groups_Claim_A_Session_Counts_By_It_At_Once()
    {
        // Act
        await SaveAsync(new Dictionary<string, string?>
        {
            [nameof(IdentityProviderOptions.GroupsClaim)] = IdentityClaims.Name,
            [nameof(IdentityProviderOptions.RequiredGroup)] = "Test user"
        });

        // Assert
        var member = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(NavEntries.Home);
            scenario.SignedInWith(Fixture);
        });

        member.Context.Response.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Provider_That_Can_Not_Work_Nothing_Changes()
    {
        // Act
        var result = await SaveAsync(new Dictionary<string, string?>
        {
            [nameof(IdentityProviderOptions.Authority)] = ""
        });

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Refused);
        result.Failures.Should().ContainSingle(failure => failure.Message.StartsWith("Issuer is not set"));
        Provider.Authority.Should().Be("https://identity.example/crawlstone");
    }

    [Theory]
    [InlineData("false", "https://wrong.example/crawlstone")]
    [InlineData("true", "https://identity.example/crawlstone")]
    public async Task Given_A_Stored_Provider_A_Restart_Takes_It_Unless_The_Switch_Is_On(string isOn, string expected)
    {
        // Arrange
        await SaveAsync(new Dictionary<string, string?>
        {
            [nameof(IdentityProviderOptions.Authority)] = "https://wrong.example/crawlstone",
            [nameof(IdentityProviderOptions.ClientSecret)] = "wrong-secret"
        });

        // Act
        await using var restarted = await _fixture.StartAgainAsync(SignInModes.IgnoreStoredSwitch, isOn);

        // Assert
        ProviderOf(restarted).Authority.Should().Be(expected);
    }

    private static OpenIdConnectOptions ProviderOf(IAlbaHost host) =>
        host.Services
            .GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(SignInSchemes.IdentityProvider);

    private async Task<SaveResult> SaveAsync(Dictionary<string, string?> values)
    {
        var section = Editor.Sections.Single(section => section.Key == IdentityProviderOptions.Section);
        var state = await Editor.ReadAsync(section, Ct);

        return await Editor.SaveAsync(section, values, state.Revision, Administrator, Ct);
    }

    // The other tests of the collection sign in with the configured provider
    public async ValueTask DisposeAsync()
    {
        var section = Editor.Sections.Single(section => section.Key == IdentityProviderOptions.Section);
        await SaveAsync(section.Settings.ToDictionary(setting => setting.Name, _ => (string?)null));
    }
}
