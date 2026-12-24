using Crawlstone.Engine.Features.Jobs.Views;
using Crawlstone.Engine.Infrastructure.Live;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Features.Jobs.Pages.Support;

// The list over a stubbed reader, a live feed of its own and a held clock
public abstract class JobsPageTestBase : ComponentTestBase
{
    protected StubJobList Jobs { get; } = new();

    protected LiveFeed Feed { get; } = new(NullLogger<LiveFeed>.Instance);

    protected FakeTimeProvider Clock { get; } = new(JobRows.Moment.AddMinutes(5));

    // In the constructor, so a test may use the navigation manager before it renders
    protected JobsPageTestBase()
    {
        Services.AddSingleton<IJobList>(Jobs);
        Services.AddSingleton<ILiveFeed>(Feed);
        Services.AddSingleton<TimeProvider>(Clock);
    }
}
