namespace Crawlstone.Engine.Features.Extraction.Models;

/// <summary>Keeps one client as long as address, key and model stay the same.</summary>
internal sealed class ModelConnections(IChatClientFactory clients, TimeProvider time)
{
    private readonly Lock _gate = new();

    private ModelConnection? _current;

    /// <summary>The connection for these settings, or a failure when they name no model.</summary>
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
