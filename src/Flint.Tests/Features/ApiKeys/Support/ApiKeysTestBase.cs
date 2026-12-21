using Flint.Features.ApiKeys;
using Flint.Infrastructure.Callers;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.ApiKeys.Support;

[Collection(nameof(ApiKeysTestCollection))]
public abstract class ApiKeysTestBase(ApiKeysFixture fixture) : TestBase(fixture)
{
    protected ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    protected Caller Member => new(CallerKind.User, null, Key.Member);

    protected IAlbaHost Other => fixture.Other;

    protected DateTimeOffset Now => Fixture.Clock.GetUtcNow();

    protected ApiKeyAdministration Keys => Host.Services.GetRequiredService<ApiKeyAdministration>();

    protected ApiKeyAdministration OtherKeys => Other.Services.GetRequiredService<ApiKeyAdministration>();

    protected IssueApiKey IssueApiKey() => new(Key.Name);

    protected Task<IssuedApiKey> IssueAsync() => IssueAsync(IssueApiKey());

    protected Task<IssuedApiKey> IssueAsync(IssueApiKey request) => Keys.IssueAsync(request, Member, Ct);
}
