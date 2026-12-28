using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Jobs.Requests;

namespace Crawlstone.Engine.Jobs.Options;

public sealed class JobsOptionsValidator : SettingsValidator<JobsOptions>
{
    public JobsOptionsValidator() : base(JobsOptions.Section)
    {
        RuleFor(options => options.Workers).Between(1, JobsOptions.MostWorkers);
        RuleFor(options => options.DefaultConcurrency).Between(1, JobsOptions.MostWorkers);
        RuleFor(options => options.MaxConcurrency).Between(1, JobsOptions.MostWorkers);
        RuleFor(options => options.MaxPagesPerCrawl).Between(1, CrawlRequestValidator.MaxPages);
        RuleFor(options => options.RetentionHours).Between(1, 8_760);
    }
}
