using Crawlstone.Engine.Features.Jobs.Running;
using Microsoft.Extensions.Hosting;

namespace Crawlstone.Engine.Tests.Infrastructure.Hosting.Support;

// Registered last, so it stops before Chrome and everything else a page needs
public sealed class FirstToStop(RunningPages pages) : IHostedService
{
    // Of how many jobs a page was still under way by then
    public int? JobsUnderWay { get; private set; }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken)
    {
        JobsUnderWay ??= pages.Jobs.Count;
        return Task.CompletedTask;
    }
}
