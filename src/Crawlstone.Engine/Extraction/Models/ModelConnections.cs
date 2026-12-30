using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Results;

namespace Crawlstone.Engine.Extraction.Models;

// Keeps one client for each address, key and model, those in use the longest
internal sealed class ModelConnections(IChatClientFactory clients, TimeProvider time)
{
    // A forgotten one only learns again what its provider refuses
    public const int Most = 200;

    private readonly Lock _gate = new();

    private readonly Dictionary<ModelAddress, ModelConnection> _known = [];

    // The one used last is at the end
    private readonly LinkedList<ModelAddress> _uses = [];

    // The connection for these settings, or a failure when they name no model
    public ModelConnection Get(LlmOptions settings)
    {
        if (!settings.NamesModel()) throw ModelFailures.NotConfigured();

        var address = ModelAddress.Of(settings);

        lock (_gate)
        {
            _uses.Remove(address);
            _uses.AddLast(address);
            if (_known.TryGetValue(address, out var known)) return known;

            // The one that goes is not disposed: calls may still run on it, and it holds no connection of its own
            if (_known.Count == Most) Forget(_uses.First!.Value);

            return _known[address] = new ModelConnection(address, clients.Create(address), time);
        }
    }

    private void Forget(ModelAddress address)
    {
        _uses.Remove(address);
        _known.Remove(address);
    }
}
