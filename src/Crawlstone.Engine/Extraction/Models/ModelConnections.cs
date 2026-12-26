using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Results;

namespace Crawlstone.Engine.Extraction.Models;

// Keeps one client as long as address, key and model stay the same
internal sealed class ModelConnections(IChatClientFactory clients, TimeProvider time)
{
    private readonly Lock _gate = new();

    private ModelConnection? _current;

    // The connection for these settings, or a failure when they name no model
    public ModelConnection Get(LlmOptions settings)
    {
        if (!settings.NamesModel()) throw ModelFailures.NotConfigured();

        var address = ModelAddress.Of(settings);

        lock (_gate)
        {
            // The one before is not disposed: calls may still run on it, and it holds no connection of its own
            if (_current?.Address != address)
                _current = new ModelConnection(address, clients.Create(address), time);

            return _current;
        }
    }
}
