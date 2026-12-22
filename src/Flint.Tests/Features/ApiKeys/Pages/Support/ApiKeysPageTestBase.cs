using Flint.Components.Ui;
using Flint.Features.ApiKeys;
using Flint.Features.ApiKeys.Pages;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Live;
using Flint.Tests.Features.ApiKeys.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Flint.Tests.Features.ApiKeys.Pages.Support;

// The page against the real host and its database, told of changes by a live feed of its own
public abstract class ApiKeysPageTestBase : ComponentTestBase, IClassFixture<ApiKeysPageFixture>, IAsyncLifetime
{
    private readonly ApiKeysPageFixture _fixture;

    // In the constructor, so a test may use the navigation manager before it renders
    protected ApiKeysPageTestBase(ApiKeysPageFixture fixture)
    {
        _fixture = fixture;
        Services.AddUi();
        Services.AddSingleton<ILiveFeed>(Feed);
        Services.AddSingleton<TimeProvider>(fixture.Clock);
        Services.AddSingleton(fixture.Host.Services.GetRequiredService<IOptionsMonitor<LimitsOptions>>());
        Services.AddSingleton(Keys);
        AddAuthorization()
            .SetAuthorized(Key.Member);
    }

    protected ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    protected ApiKeysPageFixture Fixture => _fixture;

    protected LiveFeed Feed { get; } = new(NullLogger<LiveFeed>.Instance);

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
