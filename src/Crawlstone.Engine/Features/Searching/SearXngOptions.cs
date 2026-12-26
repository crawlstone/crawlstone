using Crawlstone.Engine.Infrastructure.Settings;
using FluentValidation;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// Settings of the SearXNG provider.
/// </summary>
public sealed class SearXngOptions
{
    public const string Section = "SearXng";

    /// <summary>
    /// Where SearXNG answers, with JSON among its formats.
    /// Empty does without it.
    /// </summary>
    public string BaseUrl { get; set; } = "http://searxng:8080";
}

public sealed class SearXngOptionsValidator : SettingsValidator<SearXngOptions>
{
    public SearXngOptionsValidator() : base(SearXngOptions.Section)
    {
        RuleFor(options => options.BaseUrl)
            .Must(IsEmptyOrBaseAddress)
            .WithMessage("{PropertyName} must be an http or https URL without a password or a query.");
    }

    private static bool IsEmptyOrBaseAddress(string text) =>
        text.Length == 0
        || (Uri.TryCreate(text, UriKind.Absolute, out var url)
            && url is { Scheme: "http" or "https", UserInfo: "", Query: "", Fragment: "" });
}
