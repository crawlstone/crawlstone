using System.Threading.Channels;
using Flint.Features.Activity;
using Flint.Infrastructure.Live;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Activity.Support;

public static class RequestRecordExtensions
{
    extension(IAlbaHost host)
    {
        // Records are written behind the answer, and the live feed says when
        public async Task<RequestRecord> WaitForRecordAsync(Guid id, CancellationToken cancellationToken)
        {
            var written = Channel.CreateUnbounded<LiveUpdate>();
            using var subscription = host.Services
                .GetRequiredService<ILiveFeed>()
                .Subscribe(LiveTopics.Requests, update => written.Writer.WriteAsync(update).AsTask());

            while (true)
            {
                if (await host.FindRecordAsync(id, cancellationToken) is { } record) return record;

                await written.Reader
                    .ReadAsync(cancellationToken)
                    .AsTask()
                    .WaitAsync(Timeouts.Tracked, TimeProvider.System, cancellationToken);
            }
        }

        public async Task<RequestRecord?> FindRecordAsync(Guid id, CancellationToken cancellationToken)
        {
            await using var session = host.Services
                .GetRequiredService<IDocumentStore>()
                .QuerySession();

            return await session.LoadAsync<RequestRecord>(id, cancellationToken);
        }
    }

    extension(IScenarioResult result)
    {
        public Guid RequestId => Guid.Parse(result.Context.Response.Headers["X-Request-Id"].ToString());
    }
}
