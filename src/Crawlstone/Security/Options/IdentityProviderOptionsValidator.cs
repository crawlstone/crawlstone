using FluentValidation;

namespace Crawlstone.Security.Options;

// A provider that can't work would answer every request with a 500, so it stops the start instead
public sealed class IdentityProviderOptionsValidator : AbstractValidator<IdentityProviderOptions>
{
    private const string Example = "such as https://auth.example.com/crawlstone/";

    // Without a provider the local admin signs in alone
    public IdentityProviderOptionsValidator() => When(options => options.HasProvider, CheckProvider);

    private void CheckProvider()
    {
        RuleFor(options => options.Authority)
            .Custom((authority, context) =>
            {
                if (ProblemOf(authority) is { } problem)
                    context.AddFailure($"{KeyOf(nameof(IdentityProviderOptions.Authority))} {problem}");
            });

        RuleFor(options => options.ClientId)
            .NotEmpty()
            .WithMessage(
                $"{KeyOf(nameof(IdentityProviderOptions.ClientId))} is not set: enter the provider's client id");

        RuleFor(options => options.ClientSecret)
            .NotEmpty()
            .WithMessage(
                $"{KeyOf(nameof(IdentityProviderOptions.ClientSecret))} is not set: enter the client secret");

        RuleFor(options => options.RequiredGroup)
            .NotEmpty()
            .WithMessage(
                $"{KeyOf(nameof(IdentityProviderOptions.RequiredGroup))} is not set: name the group that may sign in");

        RuleFor(options => options.GroupsClaim)
            .NotEmpty()
            .WithMessage(
                $"{KeyOf(nameof(IdentityProviderOptions.GroupsClaim))} is not set: name the claim with the groups");

        RuleFor(options => options.Scope)
            .Must(scope => scope.Split(' ').Contains("openid"))
            .WithMessage(
                $"{KeyOf(nameof(IdentityProviderOptions.Scope))} must contain openid, such as `openid profile email`");
    }

    private static string? ProblemOf(string authority)
    {
        if (string.IsNullOrWhiteSpace(authority)) return $"is not set: enter the provider's issuer, {Example}";

        if (!Uri.TryCreate(authority, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps)
            return $"must be an address that starts with https://, {Example}";

        if (address is not { Query: "", Fragment: "", UserInfo: "" })
            return $"must be an address without a query, a fragment or a login, {Example}";

        return address.AbsolutePath.Contains("/.well-known/", StringComparison.Ordinal)
            ? $"must end before `.well-known`, which Crawlstone adds itself, {Example}"
            : null;
    }

    private static string KeyOf(string name) => $"{IdentityProviderOptions.Section}:{name}";
}
