using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

public sealed class SampleProvider
{
    [Setting("Base URL", "Where the provider answers.")]
    public string BaseUrl { get; set; } = "https://provider.example";

    [Setting("API key", "What the provider knows Crawlstone by.", Secret = true)]
    public string ApiKey { get; set; } = "";
}
