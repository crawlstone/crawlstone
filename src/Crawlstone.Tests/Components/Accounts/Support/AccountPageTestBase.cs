using System.Security.Claims;
using Crawlstone.Accounts.SecondFactor;
using Crawlstone.Accounts.Storage;
using Crawlstone.Components.Accounts;
using Crawlstone.Security.SignIn;
using Crawlstone.Tests.Accounts.Support;
using Crawlstone.Tests.Security.Support;
using Crawlstone.Ui;
using FluentValidation;
using Marten;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Components.Accounts.Support;

// The page against the real host's accounts, for the local admin or a person of the provider
[Collection(nameof(LocalSignInTestCollection))]
public abstract class AccountPageTestBase : ComponentTestBase, IAsyncLifetime
{
    private readonly LocalSignInFixture _fixture;

    protected AccountPageTestBase(LocalSignInFixture fixture)
    {
        _fixture = fixture;
        Services.AddUi();
        Services.AddValidatorsFromAssemblyContaining<Program>(ServiceLifetime.Singleton, includeInternalTypes: true);
        Services.AddSingleton<TimeProvider>(fixture.Clock);
        Services.AddSingleton(Accounts);
    }

    protected SignInTestData SignIn => Data.Of<SignInTestData>();

    protected DashboardAccounts Accounts => _fixture.Host.Services.GetRequiredService<DashboardAccounts>();

    protected string CodeOf(AuthenticatorKey key) => key.CodeAt(_fixture.Clock.GetUtcNow());

    public async ValueTask InitializeAsync() =>
        await _fixture.Host.Services
            .GetRequiredService<IDocumentStore>()
            .Advanced.Clean.DeleteDocumentsByTypeAsync(typeof(DashboardAccount), Ct);

    protected async Task<DashboardAccount> CreateAdminAsync()
    {
        var admin = await Accounts.CreateAdminAsync(SignIn.Name, SignIn.Password, Ct);
        return admin!;
    }

    protected async Task<IRenderedComponent<AccountPage>> RenderForAsync(string authenticationType)
    {
        Claim[] claims =
        [
            new(IdentityClaims.Name, SignIn.Name),
            new(IdentityClaims.SubjectId, "1")
        ];

        var identity = new ClaimsIdentity(claims, authenticationType, IdentityClaims.Name, roleType: null);
        var state = Task.FromResult(new Microsoft.AspNetCore.Components.Authorization.AuthenticationState(new(identity)));

        var cut = Render<AccountPage>(parameters => parameters.AddCascadingValue(state));
        await cut.WaitForStateAsync(() => cut.FindAll("[aria-busy=true]").Count == 0, Timeouts.Render);

        return cut;
    }

    protected Task<IRenderedComponent<AccountPage>> RenderForAdminAsync() => RenderForAsync(SignInSchemes.LocalAdmin);
}
