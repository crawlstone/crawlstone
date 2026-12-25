using Crawlstone.Engine.Infrastructure.Settings;
using FluentValidation;

namespace Crawlstone.Engine.Features.Proxies;

public sealed class ProxiesOptionsValidator : SettingsValidator<ProxiesOptions>
{
    public ProxiesOptionsValidator() : base(ProxiesOptions.Section)
    {
        RuleFor(options => options.StickyMinutes).Between(0, 1_440);
        RuleFor(options => options.FailuresToRest).Between(1, 100);
        RuleFor(options => options.RestMinutes).Between(1, 120);
        RuleFor(options => options.TestUrl)
            .Must(IsEmptyOrWebAddress)
            .WithMessage("{PropertyName} must be an http or https URL without a password.");

        RuleFor(options => options.AllowedPrivateHosts)
            .Must(entries => entries.All(IsHost))
            .WithMessage("{PropertyName} takes hosts, or host:port.");
    }

    private static bool IsEmptyOrWebAddress(string text) =>
        text.Length == 0
        || (Uri.TryCreate(text, UriKind.Absolute, out var url)
            && url is { Scheme: "http" or "https", UserInfo: "" });

    private static bool IsHost(string entry) => Uri.TryCreate($"http://{entry.Trim()}", UriKind.Absolute, out _);
}
