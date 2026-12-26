using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Activity.Support;

// The pages over stubbed readers, a live feed of their own and a held clock
public abstract class ActivityPageTestBase : ComponentTestBase
{
    protected StubRequestLog Log { get; } = new();

    protected StubActivity Stubbed { get; } = new();

    protected LiveFeed Feed { get; } = new(NullLogger<LiveFeed>.Instance);

    protected FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero));

    // In the constructor, so a test may use the navigation manager before it renders
    protected ActivityPageTestBase()
    {
        Services.AddSingleton<IRequestLogReader>(Log);
        Services.AddSingleton<IActivityReader>(Stubbed);
        Services.AddSingleton<ILiveFeed>(Feed);
        Services.AddSingleton<TimeProvider>(Clock);
        Services.AddSingleton<ToastService>();
    }
}
