using System.Collections.Concurrent;
using System.Globalization;

namespace Crawlstone.Engine.Tests.Features.Jobs.Support;

// The scripted sites of a fixture, the same ones for each of its instances
public sealed class ScriptedSites
{
    private readonly ConcurrentDictionary<string, ScriptedSite> _sites = new();

    private int _numbered;

    // A site no other test touches
    public ScriptedSite New()
    {
        var number = Interlocked.Increment(ref _numbered).ToString(CultureInfo.InvariantCulture);

        return _sites.GetOrAdd($"scripted-{number}.example", host => new ScriptedSite(host));
    }

    public ScriptedSite? Find(string host) => _sites.GetValueOrDefault(host);
}
