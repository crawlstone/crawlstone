using System.Net;
using FluentValidation;

namespace Crawlstone.Engine.Infrastructure.Http;

public sealed class TrustedProxyOptionsValidator : AbstractValidator<TrustedProxyOptions>
{
    private const string InvalidProxies =
        $"{TrustedProxyOptions.Section}:{nameof(TrustedProxyOptions.KnownProxies)} holds an entry that is no address";

    private const string InvalidNetworks =
        $"{TrustedProxyOptions.Section}:{nameof(TrustedProxyOptions.KnownNetworks)} holds an entry that is no network "
        + "in CIDR notation, such as 10.0.1.0/24";

    private const string OpenNetworks =
        $"{TrustedProxyOptions.Section}:{nameof(TrustedProxyOptions.KnownNetworks)} holds a network of every address, "
        + "so anyone could claim to be someone else. Name the proxy's own, such as 10.0.1.0/24";

    public TrustedProxyOptionsValidator()
    {
        RuleFor(options => options.KnownProxies)
            .Must(proxies => proxies.All(proxy => IPAddress.TryParse(proxy, out _)))
            .WithMessage(InvalidProxies);

        RuleFor(options => options.KnownNetworks)
            .Must(networks => networks.All(network => IPNetwork.TryParse(network, out _)))
            .WithMessage(InvalidNetworks)
            .Must(networks => !networks.Any(IsEveryone))
            .WithMessage(OpenNetworks);
    }

    // A network of everybody would let any caller claim any address, and https where there is none
    private static bool IsEveryone(string network) =>
        IPNetwork.TryParse(network, out var range) && range.PrefixLength == 0;
}
