using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Audit;
using Crawlstone.Engine.Features.Jobs.Crawling;
using Crawlstone.Engine.Features.Jobs.Demo;
using Crawlstone.Engine.Features.Jobs.Requests;
using Crawlstone.Engine.Features.Jobs.Running;
using Crawlstone.Engine.Features.Jobs.Views;
using Crawlstone.Engine.Features.Jobs.Webhooks;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.DemoData;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Infrastructure.Validation;
using FluentValidation;
using JasperFx.Events.Projections;
using Marten;
using Marten.Schema;
using Wolverine;

namespace Crawlstone.Engine.Features.Jobs;

public static class JobsRegistration
{
    internal const string PageQueue = "job-pages";

    // Far more pages than there are workers, so a robots.txt that is slow to come keeps nobody out
    private const int MostStarting = 512;

    // A hundred jobs at slow hosts with as many pages at once as a job can have
    private const int MostWaiting = 2_048;

    private static readonly EditableSetting[] EditableWebhookSettings =
    [
        new(
            Name: nameof(WebhooksOptions.SigningSecret),
            Label: "Signing secret",
            Help: "Signs every delivery, so its receiver knows that it comes from Crawlstone.",
            IsSecret: true)
    ];

    public static IServiceCollection AddJobs(this IServiceCollection services)
    {
        services.AddSingleton<IValidator<JobsOptions>, JobsOptionsValidator>();
        services.AddOptionsWithFluentValidation<JobsOptions>(JobsOptions.Section);
        services.AddSingleton<IValidator<WebhooksOptions>, WebhooksOptionsValidator>();
        services.AddOptionsWithFluentValidation<WebhooksOptions>(WebhooksOptions.Section);
        services.AddEditableSection<WebhooksOptions>(new(WebhooksOptions.Section, "Webhooks", EditableWebhookSettings));

        services.AddSingleton<Visits>();
        services.AddSingleton<HostPace>();
        services.AddSingleton<JobSweep>();
        services.AddSingleton<JobReader>();
        services.AddSingleton<OpenJobs>();
        services.AddSingleton<PageSlots>();
        services.AddSingleton<SlowShare>();
        services.AddSingleton<PageStarts>();
        services.AddSingleton<PageActions>();
        services.AddSingleton<CrawlExplorer>();
        services.AddSingleton<CrawlPatterns>();
        services.AddSingleton<JobChanges>();
        services.AddSingleton<JobStarter>();
        services.AddSingleton<BatchAppender>();
        services.AddSingleton<JobRequests>();
        services.AddSingleton<JobCanceller>();
        services.AddJobPages();
        services.AddSingleton<WebhookLanes>();
        services.AddSingleton<WebhookCalls>();
        services.AddSingleton<WebhookBodies>();
        services.AddSingleton<WebhookClient>();
        services.AddSingleton<WebhookSecret>();
        services.AddSingleton<ISecretRotation>(provider => provider.GetRequiredService<WebhookSecret>());
        services.AddSingleton<IWebhookAddresses>(provider => provider.GetRequiredService<WebhookClient>());
        services.AddSingleton<RunningPages>();
        services.AddSingleton<PageFinisher>();
        services.AddSingleton<IPageRunner, PageRunner>();
        services.AddSingleton<IRunningJobs, RunningJobs>();
        services.AddHostedService<JobWatch>();
        services.AddHostedService(provider => provider.GetRequiredService<JobSweep>());
        services.AddHostedService(provider => provider.GetRequiredService<WebhookSecret>());
        services.AddHostedService<WebhookSender>();
        services.AddAuditSource<JobsAuditSource>();
        services.AddDemoData<JobsDemoData>();
        services.ConfigureMarten(Configure);
        services.ConfigureWolverine(Configure);
        return services;
    }

    private static void Configure(StoreOptions options)
    {
        options.Projections.Add(new JobProjection(), ProjectionLifecycle.Inline);

        options.Schema
            .For<Job>()
            .Index(job => job.Status)
            .Index(job => job.KeyId!);

        options.Schema
            .For<JobProgress>()
            .Index(progress => progress.Status)
            .Index(progress => progress.PagesExpireAt!);

        // With `Attempts` it finds the next pages of a job without sorting all that wait
        options.Schema
            .For<JobPage>()
            .UniqueIndex(UniqueIndexType.Computed, page => page.JobId, page => page.UrlKey)
            .Index(page => new { page.JobId, page.FinalKey })
            .Index(page => new { page.JobId, page.State, page.Attempts, page.Ordinal })
            .Index(page => new { page.JobId, page.Ordinal })
            .Index(page => new { page.JobId, page.Place });

        options.Schema.For<JobStartFingerprint>();
        options.Schema.For<WebhookLane>();

        options.Schema
            .For<WebhookDelivery>()
            .Index(delivery => new { delivery.JobId, delivery.State, delivery.Tries, delivery.Number });
    }

    // Only `PageSlots` limits the work: what waits for its turn at a slow site must not keep others out
    private static void Configure(WolverineOptions options)
    {
        options
            .PublishMessage<ScrapeJobPage>()
            .ToLocalQueue(PageQueue)
            .MaximumParallelMessages(MostStarting);

        options
            .LocalQueue(ScrapeJobPageHandler.WaitingQueue)
            .MaximumParallelMessages(MostWaiting);
    }
}
