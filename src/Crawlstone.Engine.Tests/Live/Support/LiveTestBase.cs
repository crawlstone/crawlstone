using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Tests.Features.Fetching.Support;

namespace Crawlstone.Engine.Tests.Live.Support;

// Each test starts the app itself, since a class fixture would start for skipped tests as well
public abstract class LiveTestBase(PostgresServer server) : UnitTestBase
{
    protected const string Off = "Reaches the internet, set CRAWLSTONE_LIVE=1 to run it";

    public static bool IsLive => Environment.GetEnvironmentVariable("CRAWLSTONE_LIVE") == "1";

    protected static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    protected async Task<LiveFixture> StartAsync()
    {
        var fixture = new LiveFixture(server);
        await fixture.InitializeAsync();

        return fixture;
    }
}
