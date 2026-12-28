using System.Text.Json.Nodes;
using System.Threading.Channels;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Jobs.Webhooks;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;

public static class DeliveryWaits
{
    extension(FixtureBase fixture)
    {
        // The deliveries of a job in their order, looked at again whenever the job tells of a change
        public async Task<IReadOnlyList<WebhookDelivery>> WaitForDeliveriesAsync(
            string answer, Func<IReadOnlyList<WebhookDelivery>, bool> isReached, CancellationToken cancellationToken)
        {
            var id = JsonNode.Parse(answer)!["id"]!.GetValue<Guid>();
            var changes = Channel.CreateUnbounded<LiveUpdate>();
            using var subscription = fixture.Host.Services
                .GetRequiredService<ILiveFeed>()
                .Subscribe(LiveTopics.Job(id), update => changes.Writer.WriteAsync(update).AsTask());

            while (true)
            {
                var deliveries = await fixture.FindDeliveriesAsync(id, cancellationToken);
                if (isReached(deliveries)) return deliveries;

                await changes.Reader
                    .ReadAsync(cancellationToken)
                    .AsTask()
                    .WaitAsync(Timeouts.Tracked, TimeProvider.System, cancellationToken);
            }
        }

        private async Task<IReadOnlyList<WebhookDelivery>> FindDeliveriesAsync(
            Guid job, CancellationToken cancellationToken)
        {
            await using var session = fixture.Host.Services
                .GetRequiredService<IDocumentStore>()
                .QuerySession();

            return await session
                .Query<WebhookDelivery>()
                .Where(delivery => delivery.JobId == job)
                .OrderBy(delivery => delivery.Number)
                .ToListAsync(cancellationToken);
        }
    }
}
