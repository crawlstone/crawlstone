using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Searching;

public sealed class SerperOptions
{
    [Setting("Serper API key", "The key of the Serper search API. Empty to do without it.", Secret = true)]
    public string ApiKey { get; set; } = "";
}
