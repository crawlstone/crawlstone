using Crawlstone.Engine.Infrastructure.Authentication;
using Microsoft.Extensions.Options;

namespace Crawlstone.Infrastructure.Authentication;

// A provider that can't work would answer every request with a 500, so it stops the start instead
public sealed class AuthentikValidation : IValidateOptions<AuthentikOptions>
{
    private const string Example = "such as https://auth.example.com/application/o/crawlstone/";

    public ValidateOptionsResult Validate(string? name, AuthentikOptions options)
    {
        var failures = FailuresOf(options).ToList();

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private static IEnumerable<string> FailuresOf(AuthentikOptions options)
    {
        if (ProblemOf(options.Authority) is { } problem)
            yield return $"{KeyOf(nameof(options.Authority))} {problem}";

        if (string.IsNullOrWhiteSpace(options.ClientId))
            yield return $"{KeyOf(nameof(options.ClientId))} is not set: enter the provider's client id";

        if (string.IsNullOrWhiteSpace(options.ClientSecret))
            yield return $"{KeyOf(nameof(options.ClientSecret))} is not set: enter the provider's client secret";

        if (string.IsNullOrWhiteSpace(options.RequiredGroup))
            yield return $"{KeyOf(nameof(options.RequiredGroup))} is not set: name the group that may sign in";

        if (!options.Scope.Split(' ').Contains("openid"))
            yield return $"{KeyOf(nameof(options.Scope))} must contain openid, such as `openid profile email`";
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
