using Crawlstone.Engine.Infrastructure.Settings;
using FluentValidation;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

public sealed class SampleOptionsValidator : SettingsValidator<SampleOptions>
{
    public const string RefusedPrefix = "refused-";

    public SampleOptionsValidator()
    {
        RuleFor(options => options.DelayMs).Between(0, 60_000);
        RuleFor(options => options.Ratio).Between(0.0, 1.0);
        RuleFor(options => options.Provider.BaseUrl)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .WithMessage("{PropertyName} must be a URL.");

        RuleFor(options => options)
            .Must(options => options.Low <= options.High)
            .WithMessage("Low must not be above High.")
            .Must(options => options.Low < 0 == options.High < 0)
            .WithMessage("Low and High must have the same sign.")
            .Must(options => options.Provider.ApiKey.Length == 0 || !options.Provider.BaseUrl.StartsWith("http://"))
            .WithMessage("An API key needs an https base URL.");

        // Refuses one key and, as a careless validator would, says which
        RuleFor(options => options.Provider.ApiKey)
            .Must(key => !key.StartsWith(RefusedPrefix, StringComparison.Ordinal))
            .WithMessage("The key {PropertyValue} is not accepted.");
    }
}
