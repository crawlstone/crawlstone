namespace Crawlstone.Engine.Jobs;

// Each key reads its own jobs
internal sealed class NoJobSharing : IJobSharing
{
    public Task<IReadOnlyCollection<Guid>> ListKeysAsync(Guid keyId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyCollection<Guid>>([]);
}
