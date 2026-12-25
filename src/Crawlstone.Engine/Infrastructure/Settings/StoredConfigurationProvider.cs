namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// The configuration the dashboard stored. It starts empty, since decrypting the values takes the built host's
/// services, and every publish reloads the options bound to it.
/// </summary>
public sealed class StoredConfigurationProvider : ConfigurationProvider, IConfigurationSource
{
    // The same one for every rebuild of the configuration, or it would lose what was published
    public IConfigurationProvider Build(IConfigurationBuilder builder) => this;

    public void Publish(IReadOnlyDictionary<string, string?> values)
    {
        Data = new Dictionary<string, string?>(values, StringComparer.OrdinalIgnoreCase);
        OnReload();
    }
}
