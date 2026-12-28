using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Tests.Components.ApiKeys.Support;

// Changes by somebody who has just looked at the key
public static class KeyChanges
{
    extension(ApiKeyAdministration keys)
    {
        public async Task RenameAsync(Guid id, string name, Caller by, CancellationToken cancellationToken) =>
            await keys.RenameAsync(await keys.SeeAsync(id, cancellationToken), name, by, cancellationToken);

        public async Task ChangeLimitAsync(Guid id, int? limit, Caller by, CancellationToken cancellationToken) =>
            await keys.ChangeLimitAsync(await keys.SeeAsync(id, cancellationToken), limit, by, cancellationToken);

        public async Task<IssuedApiKey> RotateAsync(
            Guid id, TimeSpan grace, Caller by, CancellationToken cancellationToken) =>
            await keys.RotateAsync(await keys.SeeAsync(id, cancellationToken), grace, by, cancellationToken);

        public async Task RevokeAsync(Guid id, Caller by, CancellationToken cancellationToken) =>
            await keys.RevokeAsync(await keys.SeeAsync(id, cancellationToken), by, cancellationToken);

        // One that is not there looks like any other
        private async Task<ApiKey> SeeAsync(Guid id, CancellationToken cancellationToken)
        {
            var overviews = await keys.ListAsync(cancellationToken);

            return overviews.SingleOrDefault(overview => overview.Key.Id == id)?.Key
                ?? new ApiKey(id, "", "", "", null, null, null, null, null, default, null);
        }
    }
}
