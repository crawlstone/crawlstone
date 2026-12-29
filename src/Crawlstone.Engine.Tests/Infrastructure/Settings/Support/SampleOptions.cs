using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

// An editable section with every kind of setting and a rule across two settings, as a feature declares one
public sealed class SampleOptions
{
    public const string Section = "Sample";

    public const string DelayPath = $"{Section}:{nameof(Delay)}";

    public const string UrlPath = $"{Section}:{nameof(Url)}";

    public const string ApiKeyPath = $"{Section}:{nameof(ApiKey)}";

    public static EditableSection Editable { get; } = new(
        Section,
        "Sample",
        [
            new(nameof(Delay), "Delay", "How long the sample waits."),
            new(nameof(Url), "Address", "Where the sample answers."),
            new(nameof(ApiKey), "API key", "The key of the sample.", IsSecret: true)
            {
                SentTo = nameof(Url)
            },
            new(nameof(Enabled), "Enabled", "Switches the sample."),
            new(nameof(Count), "Count", "How many samples are taken.")
            {
                Unit = "samples"
            },
            new(nameof(Ratio), "Ratio", "A part of the whole."),
            new(nameof(Mode), "Mode", "When to sample.")
            {
                Choices =
                [
                    new(nameof(SampleMode.Always), "Every time"),
                    new(nameof(SampleMode.OnDemand), "When asked")
                ]
            }
        ]);

    public string Delay { get; set; } = "250";

    public string Url { get; set; } = "https://sample.example/";

    public string ApiKey { get; set; } = "";

    public bool Enabled { get; set; } = true;

    public int Count { get; set; } = 5;

    public double Ratio { get; set; } = 0.5;

    public SampleMode Mode { get; set; }

    // Only the configuration sets it
    public int Fixed { get; set; } = 1;
}
