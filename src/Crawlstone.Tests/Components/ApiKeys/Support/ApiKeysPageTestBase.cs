using Crawlstone.Components.ApiKeys;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.ApiKeys.Usage;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Ui;
using FluentValidation;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Tests.Components.ApiKeys.Support;

// The page against the real host and its database, with the host's live feed, which the administration publishes on
public abstract class ApiKeysPageTestBase : ComponentTestBase, IClassFixture<ApiKeysPageFixture>, IAsyncLifetime
{
    private readonly ApiKeysPageFixture _fixture;

    // In the constructor, so a test may use the navigation manager before it renders
    protected ApiKeysPageTestBase(ApiKeysPageFixture fixture)
    {
        _fixture = fixture;
        Services.AddUi();
        Services.AddValidatorsFromAssemblyContaining<Program>(ServiceLifetime.Singleton, includeInternalTypes: true);
        Services.AddSingleton(Feed);
        Services.AddSingleton<TimeProvider>(fixture.Clock);
        Services.AddSingleton(fixture.Host.Services.GetRequiredService<IOptionsMonitor<LimitsOptions>>());
        Services.AddSingleton(Keys);
        AddAuthorization()
            .SetAuthorized(Key.Member);
    }

    protected ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    protected ApiKeysPageFixture Fixture => _fixture;

    protected ILiveFeed Feed => _fixture.Host.Services.GetRequiredService<ILiveFeed>();

    protected ApiKeyAdministration Keys => _fixture.Host.Services.GetRequiredService<ApiKeyAdministration>();

    protected IDocumentStore Store => _fixture.Host.Services.GetRequiredService<IDocumentStore>();

    protected Caller Member => new(CallerKind.User, null, Key.Member);

    public async ValueTask InitializeAsync()
    {
        await Store.Advanced.Clean.DeleteDocumentsByTypeAsync(typeof(ApiKey), Ct);
        await Store.Advanced.Clean.DeleteDocumentsByTypeAsync(typeof(ApiKeyUsage), Ct);
    }

    protected async Task<IssuedApiKey> IssueAsync(int? limit = null) =>
        await Keys.IssueAsync(new IssueApiKey(Key.Name, limit), Member, Ct);

    protected async Task<ApiKey> StoredAsync(Guid id)
    {
        var keys = await Keys.ListAsync(Ct);
        return keys.Single(overview => overview.Key.Id == id).Key;
    }

    protected IRenderedComponent<ApiKeysPage> RenderPage() => Render<ApiKeysPage>();

    protected async Task<IRenderedComponent<ApiKeysPage>> RenderListAsync()
    {
        var cut = RenderPage();
        await cut.WaitForStateAsync(() => cut.FindAll("tbody tr").Count > 0, Timeouts.Render);
        return cut;
    }

    protected async Task<IRenderedComponent<ApiKeysPage>> RenderEmptyAsync()
    {
        var cut = RenderPage();
        await cut.WaitForStateAsync(() => cut.FindAll(".empty-state").Count > 0, Timeouts.Render);
        return cut;
    }
}
