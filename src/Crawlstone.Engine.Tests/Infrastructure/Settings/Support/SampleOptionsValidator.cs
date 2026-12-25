using Crawlstone.Engine.Infrastructure.Settings;
using FluentValidation;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

public sealed class SampleOptionsValidator : SettingsValidator<SampleOptions>
{
    public const string RefusedPrefix = "refused-";

    public SampleOptionsValidator() : base(SampleOptions.Section)
    {
        RuleFor(options => options.Delay)
            .Must(text => int.TryParse(text, out var delay) && delay is >= 0 and <= 60_000)
            .WithMessage("{PropertyName} must be between 0 and 60000.");

        RuleFor(options => options.Url)
            .Must((options, url) => options.ApiKey.Length == 0 || !url.StartsWith("http://", StringComparison.Ordinal))
            .WithMessage("{PropertyName} must start with https beside an API key.");

        // Refuses one key and, as a careless validator would, says which
        RuleFor(options => options.ApiKey)
            .Must(key => !key.StartsWith(RefusedPrefix, StringComparison.Ordinal))
            .WithMessage("The key {PropertyValue} is not accepted.");
    }
}
