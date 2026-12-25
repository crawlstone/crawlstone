using FluentValidation;

namespace Crawlstone.Infrastructure.Authentication;

// A provider that can't work would answer every request with a 500, so it stops the start instead
public sealed class AuthentikOptionsValidator : AbstractValidator<AuthentikOptions>
{
    private const string Example = "such as https://auth.example.com/application/o/crawlstone/";

    public AuthentikOptionsValidator()
    {
        RuleFor(options => options.Authority)
            .Custom((authority, context) =>
            {
                if (ProblemOf(authority) is { } problem)
                    context.AddFailure($"{KeyOf(nameof(AuthentikOptions.Authority))} {problem}");
            });

        RuleFor(options => options.ClientId)
            .NotEmpty()
            .WithMessage($"{KeyOf(nameof(AuthentikOptions.ClientId))} is not set: enter the provider's client id");

        RuleFor(options => options.ClientSecret)
            .NotEmpty()
            .WithMessage(
                $"{KeyOf(nameof(AuthentikOptions.ClientSecret))} is not set: enter the provider's client secret");

        RuleFor(options => options.RequiredGroup)
            .NotEmpty()
            .WithMessage(
                $"{KeyOf(nameof(AuthentikOptions.RequiredGroup))} is not set: name the group that may sign in");

        RuleFor(options => options.Scope)
            .Must(scope => scope.Split(' ').Contains("openid"))
            .WithMessage(
                $"{KeyOf(nameof(AuthentikOptions.Scope))} must contain openid, such as `openid profile email`");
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

    private static string KeyOf(string name) => $"{AuthentikOptions.Section}:{name}";
}
