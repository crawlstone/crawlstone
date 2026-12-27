using Crawlstone.Accounts.Forms;
using Crawlstone.Accounts.SecondFactor;
using Crawlstone.Accounts.Storage;
using Crawlstone.Components.Pages;
using Crawlstone.Security.Routes;
using Crawlstone.Tests.Security.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Accounts.Support;

// Each test starts with a Crawlstone nobody has set up
[Collection(nameof(LocalSignInTestCollection))]
public abstract class LocalSignInTestBase(LocalSignInFixture fixture) : TestBase(fixture), IAsyncLifetime
{
    protected SignInTestData SignIn => Data.Of<SignInTestData>();

    protected DashboardAccounts Accounts => Host.Services.GetRequiredService<DashboardAccounts>();

    protected TestBrowser NewBrowser(string address = "::1") => new(Host, $"{SignIn.Network}{address}");

    public async ValueTask InitializeAsync() => await WipeAsync<DashboardAccount>();

    protected async Task<DashboardAccount> CreateAdminAsync()
    {
        var admin = await Accounts.CreateAdminAsync(SignIn.Name, SignIn.Password, Ct);
        return admin!;
    }

    protected async Task<(AuthenticatorKey Key, IReadOnlyList<string> Codes)> CreateAdminWithSecondFactorAsync()
    {
        var key = AuthenticatorKey.Create();
        await CreateAdminAsync();
        var codes = await Accounts.TurnOnAsync(key, Ct);

        return (key, codes!);
    }

    protected static Task<BrowserAnswer> SetUpAsync(TestBrowser browser, string name, string password, string repeated) =>
        browser.SubmitAsync(AnonymousRoutes.Setup, new Dictionary<string, string>
        {
            [nameof(SetupForm.Name)] = name,
            [nameof(SetupForm.Password)] = password,
            [nameof(SetupForm.Repeated)] = repeated
        });

    protected static Task<BrowserAnswer> SignInAsync(
        TestBrowser browser, string name, string password, string returnUrl = LocalUrls.Home) =>
        browser.SubmitAsync(AnonymousRoutes.SignIn, new Dictionary<string, string>
        {
            [SignInDocument.NameField] = name,
            [SignInDocument.PasswordField] = password,
            [SignInAddress.ReturnUrl] = returnUrl
        });

    protected static Task<BrowserAnswer> EnterCodeAsync(TestBrowser browser, string code) =>
        browser.SubmitAsync(AnonymousRoutes.SignInCode, new Dictionary<string, string>
        {
            [SignInCodeDocument.CodeField] = code
        });

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
