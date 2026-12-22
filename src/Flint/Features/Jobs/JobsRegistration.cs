using Flint.Features.Audit;
using Flint.Features.Jobs.Requests;
using JasperFx.Events.Projections;
using Marten;
using Marten.Schema;

namespace Flint.Features.Jobs;

public static class JobsRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddJobs()
        {
            services.AddSingleton<JobRequests>();
            services.AddAuditSource<JobsAuditSource>();
            services.ConfigureMarten(Configure);
            return services;
        }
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

        // The second one finds the next pages of a job without sorting all that wait
        options.Schema
            .For<JobPage>()
            .UniqueIndex(UniqueIndexType.Computed, page => page.JobId, page => page.UrlKey)
            .Index(page => new { page.JobId, page.State, page.Attempts, page.Ordinal })
            .Index(page => new { page.JobId, page.Ordinal });

        options.Schema.For<JobStartFingerprint>();
    }
}
