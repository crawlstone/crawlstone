using FluentValidation;

namespace Crawlstone.Engine.Features.Compat;

public sealed class PublicAddressOptionsValidator : AbstractValidator<PublicAddressOptions>
{
    public PublicAddressOptionsValidator()
    {
        RuleFor(options => options.PublicUrl)
            .Must(IsEmptyOrWebAddress)
            .WithMessage("Crawlstone:PublicUrl must be an http or https address.");
    }

    private static bool IsEmptyOrWebAddress(string text) =>
        text.Length == 0
        || (Uri.TryCreate(text, UriKind.Absolute, out var url)
            && url is { Scheme: "http" or "https", Query: "", Fragment: "", UserInfo: "" });
}
