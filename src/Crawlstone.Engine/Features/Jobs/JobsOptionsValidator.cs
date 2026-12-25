using Crawlstone.Engine.Features.Jobs.Requests;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Jobs;

public sealed class JobsOptionsValidator : SettingsValidator<JobsOptions>
{
    public JobsOptionsValidator() : base(JobsOptions.Section)
    {
        RuleFor(options => options.Workers).Between(1, JobsOptions.MostWorkers);
        RuleFor(options => options.DefaultConcurrency).Between(1, JobsOptions.MostWorkers);
        RuleFor(options => options.MaxConcurrency).Between(1, JobsOptions.MostWorkers);
        RuleFor(options => options.MaxPagesPerCrawl).Between(1, CrawlRules.MaxPages);
        RuleFor(options => options.RetentionHours).Between(1, 8_760);
    }
}
