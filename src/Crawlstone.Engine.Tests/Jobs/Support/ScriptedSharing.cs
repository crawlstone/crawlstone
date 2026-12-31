using System.Collections.Concurrent;
using Crawlstone.Engine.Jobs;

namespace Crawlstone.Engine.Tests.Jobs.Support;

// The keys of a host that belong together, once a test has said so
public sealed class ScriptedSharing : IJobSharing
{
    private readonly ConcurrentDictionary<Guid, IReadOnlyCollection<Guid>> _groups = new();

    public void Share(params Guid[] keys)
    {
        foreach (var key in keys) _groups[key] = keys;
    }

    public Task<IReadOnlyCollection<Guid>> ListKeysAsync(Guid keyId, CancellationToken cancellationToken) =>
        Task.FromResult(_groups.GetValueOrDefault(keyId, []));
}
