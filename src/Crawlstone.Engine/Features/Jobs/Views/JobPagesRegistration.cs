using Crawlstone.Engine.Features.Jobs.Webhooks;
using Marten;

namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>What the dashboard's pages of jobs read through.</summary>
public static class JobPagesRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddJobPages()
        {
            services.AddSingleton<IJobList, JobList>();
            services.AddSingleton<IJobDetail, JobDetail>();

            // The latest events of a job, without sorting all of its ten thousand
            services.ConfigureMarten(options => options.Schema
                .For<WebhookDelivery>()
                .Index(delivery => new { delivery.JobId, delivery.Number }));

            return services;
        }
    }
}
