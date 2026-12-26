using Crawlstone.Engine.Features.Scraping;
using FluentValidation;

namespace Crawlstone.Engine.Features.Jobs.Requests;

// The rules crawls and batches share; the refusal names the first broken field, and all of `scrape` at once
internal sealed class JobRequestValidator : AbstractValidator<IJobRequest>
{
    private static readonly Uri AnyPage = new("https://example.org/");

    public JobRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.Concurrency)
            .GreaterThanOrEqualTo(1)
            .WithMessage("At least one page must run at a time.");

        RuleFor(request => request.Webhook!).SetValidator(new JobWebhookValidator());

        // Once before the start, or every page would fail for the same reason
        RuleFor(request => request.Scrape.For(AnyPage))
            .SetValidator(new ScrapeRequestValidator())
            .OverridePropertyName(nameof(IJobRequest.Scrape));
    }
}
