using Crawlstone.Engine.Features.Fetching.Addresses;
using Crawlstone.Engine.Infrastructure.Settings;
using FluentValidation;

namespace Crawlstone.Engine.Features.Fetching;

public sealed class FetchingOptionsValidator : SettingsValidator<FetchingOptions>
{
    // A line break would start a header of its own, and `$` would let one stand at the end
    private const string HeaderText = @"^[ -~]*\z";

    private const string HeaderProblem = "{PropertyName} takes plain letters, digits and signs, no accents.";

    private const string EmptyProblem = "{PropertyName} can't be empty.";

    public FetchingOptionsValidator() : base(FetchingOptions.Section)
    {
        RuleFor(options => options.RobotsAgent)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(EmptyProblem)
            .Matches(@"^[A-Za-z_-]+\z")
            .WithMessage("{PropertyName} takes letters, hyphens and underscores.");

        RuleFor(options => options.UserAgent)
            .Matches(HeaderText)
            .WithMessage(HeaderProblem);

        RuleFor(options => options.AcceptLanguage)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(EmptyProblem)
            .Matches(HeaderText)
            .WithMessage(HeaderProblem);

        RuleFor(options => options.HostConcurrency).Between(1, 64);
        RuleFor(options => options.HostDelayMs).Between(0, 60_000);
        RuleFor(options => options.ConnectTimeoutSeconds).Between(1, 60);
        RuleFor(options => options.MaxBodyMegabytes).Between(1, 500);
        RuleFor(options => options.RememberRungHours).Between(0, 720);

        RuleFor(options => options.AllowedPrivateHosts)
            .Must(entries => entries.All(entry => AllowedHost.Parse(entry) is not null))
            .WithMessage("{PropertyName} takes host names or host:port.");

        RuleFor(options => options.RefusedAddresses)
            .Must(entries => entries.All(entry => RefusedNetwork.Parse(entry) is not null))
            .WithMessage("{PropertyName} takes IP addresses or CIDR networks.");
    }
}
