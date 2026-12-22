using System.Text.Json.Nodes;
using System.Threading.Channels;
using Flint.Features.Jobs.Webhooks;
using Flint.Infrastructure.Live;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Security.Secrets.Support;

public static class DeliveryWaits
{
    extension(FixtureBase fixture)
    {
        // The first delivery of a job, looked at again whenever the job tells of a change
        public async Task<WebhookDelivery> WaitForDeliveryAsync(
            string answer, Func<WebhookDelivery, bool> isReached, CancellationToken cancellationToken)
        {
            var id = JsonNode.Parse(answer)!["id"]!.GetValue<Guid>();
            var changes = Channel.CreateUnbounded<LiveUpdate>();
            using var subscription = fixture.Host.Services
                .GetRequiredService<ILiveFeed>()
                .Subscribe(LiveTopics.Job(id), update => changes.Writer.WriteAsync(update).AsTask());

            while (true)
            {
                var delivery = await fixture.FindDeliveryAsync(id, cancellationToken);
                if (delivery is not null && isReached(delivery)) return delivery;

                await changes.Reader
                    .ReadAsync(cancellationToken)
                    .AsTask()
                    .WaitAsync(Timeouts.Tracked, TimeProvider.System, cancellationToken);
            }
        }

        private async Task<WebhookDelivery?> FindDeliveryAsync(Guid job, CancellationToken cancellationToken)
        {
            await using var session = fixture.Host.Services
                .GetRequiredService<IDocumentStore>()
                .QuerySession();

            return await session
                .Query<WebhookDelivery>()
                .Where(delivery => delivery.JobId == job)
                .OrderBy(delivery => delivery.Number)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
