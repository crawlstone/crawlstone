using Crawlstone.Engine.Infrastructure.Settings;
using FluentValidation;

namespace Crawlstone.Engine.Features.Extraction;

public sealed class LlmOptionsValidator : SettingsValidator<LlmOptions>
{
    public LlmOptionsValidator() : base(LlmOptions.Section)
    {
        RuleFor(options => options.BaseUrl)
            .Must(IsEmptyOrWebAddress)
            .WithMessage("{PropertyName} must be an http or https address without a user name, a query or a fragment.");

        RuleFor(options => options.ApiKey).HeaderKey();
        RuleFor(options => options.Model)
            .MaximumLength(200)
            .WithMessage("{PropertyName} takes {MaxLength} characters at most.");

        RuleFor(options => options.MaxInputTokens).Between(1_000, 2_000_000);
        RuleFor(options => options.MaxOutputTokens).Between(100, 200_000);
        RuleFor(options => options.TimeoutSeconds).Between(5, 300);
        RuleFor(options => options.ConcurrentPages).Between(1, 256);
        RuleFor(options => options.Temperature).Between(0.0, 2.0);
    }

    // A password in the address would end up in spans, and a query is lost when the path is added
    private static bool IsEmptyOrWebAddress(string text) =>
        text.Trim().Length == 0
        || (Uri.TryCreate(text.Trim(), UriKind.Absolute, out var address)
            && address is { Scheme: "http" or "https", Host.Length: > 0, UserInfo: "", Query: "", Fragment: "" });
}
