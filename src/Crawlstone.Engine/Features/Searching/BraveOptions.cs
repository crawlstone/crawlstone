namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// Settings of the Brave provider.
/// </summary>
public sealed class BraveOptions
{
    /// <summary>
    /// The key of the Brave search API.
    /// Empty does without it.
    /// </summary>
    public string ApiKey { get; set; } = "";
}
