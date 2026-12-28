namespace Crawlstone.Engine.Infrastructure.Settings;

// Empty at first, since decrypting the values takes the built host's services
/// <summary>
/// The configuration the dashboard stored; it starts empty, and every publish reloads the bound options.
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
