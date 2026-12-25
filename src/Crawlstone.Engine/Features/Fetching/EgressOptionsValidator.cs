using FluentValidation;

namespace Crawlstone.Engine.Features.Fetching;

public sealed class EgressOptionsValidator : AbstractValidator<EgressOptions>
{
    private const string Problem =
        $"{EgressOptions.Section}:SystemProxy, or {EgressOptions.EnvironmentVariable} where it is empty, must be the "
        + "http or https address of a proxy, such as http://proxy:3128";

    public EgressOptionsValidator()
    {
        RuleFor(options => options.SystemProxyAddress)
            .Must(address => address is { Scheme: "http" or "https", Host.Length: > 0 })
            .When(options => !string.IsNullOrEmpty(options.SystemProxy))
            .WithMessage(Problem);
    }
}
