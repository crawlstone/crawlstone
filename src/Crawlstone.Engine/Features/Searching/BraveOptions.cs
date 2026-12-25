using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Searching;

public sealed class BraveOptions
{
    [Setting("Brave API key", "The key of the Brave search API. Empty to do without it.", Secret = true)]
    public string ApiKey { get; set; } = "";
}
