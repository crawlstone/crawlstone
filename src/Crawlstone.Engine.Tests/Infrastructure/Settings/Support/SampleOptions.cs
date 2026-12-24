using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

// Every kind of setting, a rule across two of them and a secret, as a feature declares them
[RuntimeSettings(Name, Order = 1000)]
public sealed class SampleOptions : IValidatableObject
{
    public const string Name = "Sample";

    public const string DelayPath = $"{Name}:{nameof(DelayMs)}";

    public const string LowPath = $"{Name}:{nameof(Low)}";

    public const string HighPath = $"{Name}:{nameof(High)}";

    public const string HostsPath = $"{Name}:{nameof(Hosts)}";

    public const string ModePath = $"{Name}:{nameof(Mode)}";

    public const string EnabledPath = $"{Name}:{nameof(Enabled)}";

    public const string ApiKeyPath = $"{Name}:{nameof(Provider)}:{nameof(SampleProvider.ApiKey)}";

    public const string UrlPath = $"{Name}:{nameof(Provider)}:{nameof(SampleProvider.BaseUrl)}";

    [Setting("Enabled", "Switches the sample.")]
    public bool Enabled { get; set; } = true;

    [Setting("Delay", "Time between two samples.", Unit = "ms"), Range(0, 60_000)]
    public int DelayMs { get; set; } = 250;

    [Setting("Low", "The lower end.")]
    public int Low { get; set; } = 5;

    [Setting("High", "The upper end.")]
    public int High { get; set; } = 20;

    [Setting("Ratio", "A part of the whole."), Range(0.0, 1.0)]
    public double Ratio { get; set; } = 0.5;

    [Setting("Mode", "When to sample.")]
    public SampleMode Mode { get; set; }

    [Setting("Hosts", "The hosts to sample.")]
    public string[] Hosts { get; set; } = ["default.example"];

    public SampleProvider Provider { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Low > High) yield return new ValidationResult("Low must not be above High.");
        if (Low < 0 != High < 0) yield return new ValidationResult("Low and High must have the same sign.");
    }
}
