namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// Settings of the Serper provider.
/// </summary>
public sealed class SerperOptions
{
    /// <summary>
    /// The key of the Serper search API.
    /// Empty does without it.
    /// </summary>
    public string ApiKey { get; set; } = "";
}
