using System.Threading.Channels;
using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Infrastructure.Live;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Features.Activity.Support;

public static class RequestRecordExtensions
{
    extension(IAlbaHost host)
    {
        // Records are written behind the answer, and the live feed says when
        public Task<RequestRecord> WaitForRecordAsync(Guid id, CancellationToken cancellationToken) =>
            host.WaitForAsync(() => host.FindRecordAsync(id, cancellationToken), cancellationToken);

        // For a call whose answer, and with it the id, never came
        public Task<RequestRecord> WaitForRecordOfHostAsync(string name, CancellationToken cancellationToken) =>
            host.WaitForAsync(() => host.FindRecordOfHostAsync(name, cancellationToken), cancellationToken);

        private async Task<RequestRecord> WaitForAsync(
            Func<Task<RequestRecord?>> find, CancellationToken cancellationToken)
        {
            var written = Channel.CreateUnbounded<LiveUpdate>();
            using var subscription = host.Services
                .GetRequiredService<ILiveFeed>()
                .Subscribe(LiveTopics.Requests, update => written.Writer.WriteAsync(update).AsTask());

            while (true)
            {
                if (await find() is { } record) return record;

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

        private async Task<RequestRecord?> FindRecordOfHostAsync(string name, CancellationToken cancellationToken)
        {
            await using var session = host.Services
                .GetRequiredService<IDocumentStore>()
                .QuerySession();

            return await session
                .Query<RequestRecord>()
                .FirstOrDefaultAsync(record => record.Host == name, cancellationToken);
        }
    }

    extension(IScenarioResult result)
    {
        public Guid RequestId => Guid.Parse(result.Context.Response.Headers["X-Request-Id"].ToString());
    }
}
