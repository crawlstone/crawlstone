using FluentValidation;

namespace Crawlstone.Engine.Fetch.Browsing;

internal sealed class ChromeOptionsValidator : AbstractValidator<ChromeOptions>
{
    public ChromeOptionsValidator()
    {
        RuleFor(options => options.Path)
            .Must(path => string.IsNullOrEmpty(path) || File.Exists(path))
            .WithMessage($"{ChromeOptions.EnvironmentVariable} names no file");

        RuleFor(options => options.Sandbox)
            .IsInEnum()
            .WithMessage($"{ChromeOptions.SandboxKey} must be auto, on or off");
    }
}
