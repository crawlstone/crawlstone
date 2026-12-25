using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

// An editable section with a secret and a rule across two settings, as a feature declares one
public sealed class SampleOptions
{
    public const string Name = "Sample";

    public const string Section = $"Crawlstone:{Name}";

    public const string DelayPath = $"{Name}:{nameof(Delay)}";

    public const string UrlPath = $"{Name}:{nameof(Url)}";

    public const string ApiKeyPath = $"{Name}:{nameof(ApiKey)}";

    public static EditableSection Editable { get; } = new(
        Section,
        "Sample",
        [
            new(nameof(Delay), "Delay", "How long the sample waits."),
            new(nameof(Url), "Address", "Where the sample answers."),
            new(nameof(ApiKey), "API key", "The key of the sample.", IsSecret: true)
        ]);

    public string Delay { get; set; } = "250";

    public string Url { get; set; } = "https://sample.example/";

    public string ApiKey { get; set; } = "";

    // Only the configuration sets it
    public int Fixed { get; set; } = 1;
}
