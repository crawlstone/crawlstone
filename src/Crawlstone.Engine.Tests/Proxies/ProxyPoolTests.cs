using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Proxies.Checks;
using Crawlstone.Engine.Proxies.Health;
using Crawlstone.Engine.Proxies.Options;
using Crawlstone.Engine.Proxies.Selection;
using Crawlstone.Engine.Tests.Proxies.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Proxies;

public class ProxyPoolTests(ProxiesFixture fixture) : ProxiesTestBase(fixture)
{
    [Fact]
    public async Task Given_No_Proxy_None_Is_Picked()
    {
        // Act
        var picked = await PickAsync();

        // Assert
        picked.Should().BeNull();
    }

    [Fact]
    public async Task Given_No_Proxy_There_Is_None_And_A_Resting_One_Still_Counts()
    {
        // Arrange
        var before = await Pool.HasProxiesAsync(Ct);
        var id = await AddAsync(Proxy.Details);

        // Act
        await ReportAsync(Pool, id, ProxyOutcome.WrongPassword);
        var picked = await PickAsync();
        var after = await Pool.HasProxiesAsync(Ct);

        // Assert
        before.Should().BeFalse();
        picked.Should().BeNull();
        after.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Site_Fetched_Through_A_Proxy_The_Next_Page_Takes_It_Again()
    {
        // Arrange
        await AddAsync(Proxy.Details);
        var second = await AddAsync(Proxy.Details.Updated);
        await ReportAsync(Pool, second, ProxyOutcome.Worked);

        // Act
        var picked = new[] { await PickAsync(), await PickAsync(), await PickAsync() };

        // Assert
        picked.Should().OnlyContain(proxy => proxy!.Id == second);
    }

    [Fact]
    public async Task Given_Failures_Seen_By_Two_Instances_They_Count_Together_And_The_Proxy_Rests_For_Both()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);

        // Act
        await ReportAsync(Pool, id, ProxyOutcome.Unreachable);
        await ReportAsync(OtherPool, id, ProxyOutcome.Unreachable);
        var before = await PickAsync();
        await ReportAsync(OtherPool, id, ProxyOutcome.Unreachable);
        Fixture.Clock.Advance(ProxyCatalog.MaxAge);

        // Assert
        var here = await PickAsync();
        var there = await PickAsync(OtherPool);
        here.Should().BeNull();
        there.Should().BeNull();
        before.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_Failures_At_The_Same_Moment_None_Is_Lost()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        var pools = Enumerable
            .Range(0, 20)
            .Select(number => number % 2 == 0 ? Pool : OtherPool);

        // Act
        await Task.WhenAll(pools.Select(pool => ReportAsync(pool, id, ProxyOutcome.Unreachable)));
        await OtherService<ProxyHealthWriter>().FlushAsync(Ct);

        // Assert
        var state = await StateOfAsync(id);
        state.Health!.Rests.Should().Be(1);
        state.Health.Failures.Should().Be(20);
    }

    [Fact]
    public async Task Given_A_Site_That_Refuses_A_Proxy_Only_That_Site_Loses_It()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        await ReportAsync(Pool, id, ProxyOutcome.Blocked);

        // Act
        var refused = await PickAsync(OtherPool);
        var elsewhere = await Pool.PickAsync(new ProxyWish("other.test", null, []), Ct);
        Fixture.Clock.Advance(TimeSpan.FromMinutes(30));
        var later = await PickAsync();

        // Assert
        refused.Should().BeNull();
        later!.Id.Should().Be(id);
        elsewhere!.Id.Should().Be(id);
        (await StateOfAsync(id)).Health!.Failures.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Refused_Password_The_Proxy_Rests_And_Says_Why()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);

        // Act
        await ReportAsync(Pool, id, ProxyOutcome.WrongPassword);

        // Assert
        var state = await StateOfAsync(id);
        state.IsAvailable.Should().BeFalse();
        state.Health!.LastError.Should().Be("Rejected the credentials");
        state.Health.RestUntil.Should().Be(Now + TimeSpan.FromHours(1));
    }

    [Fact]
    public async Task Given_A_Rest_That_Is_Over_The_Proxy_Is_Back_Once_It_Passed_A_Test()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var id = await AddAsync(DetailsOf(proxy.Address));
        await FailAsync(id, times: 3);
        SetTestPage();

        // Act
        var untested = await PickAsync();
        await Service<ProxyChecks>().RunAsync(id, Ct);
        var tested = await PickAsync();

        // Assert
        untested.Should().BeNull();
        tested!.Id.Should().Be(id);
    }

    [Fact]
    public async Task Given_Two_Instances_Only_One_Takes_A_Rested_Proxy_To_Its_Test()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        await FailAsync(id, times: 3);

        SetTestPage();
        var later = StorageAt(Now.AddMinutes(11));

        // Act
        var taken = await Task.WhenAll(later.TakeRestedAsync(1, Ct), later.TakeRestedAsync(1, Ct));

        // Assert
        taken.SelectMany(ids => ids).Should().Equal(id);
    }

    [Fact]
    public async Task Given_Several_Sites_A_Proxy_Does_Not_Reach_It_Is_Tested()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        SetTestPage();

        var checks = ActivatorUtilities.CreateInstance<ProxyChecks>(Host.Services);
        var pool = ActivatorUtilities.CreateInstance<ProxyPool>(Host.Services, checks);
        var waiting = checks.WaitingAsync(Ct).GetAsyncEnumerator(Ct);
        var next = waiting.MoveNextAsync();

        // Act
        await ReportAsync(pool, id, ProxyOutcome.SiteUnreachable, "one.test");
        await ReportAsync(pool, id, ProxyOutcome.SiteUnreachable, "one.test");
        await ReportAsync(pool, id, ProxyOutcome.SiteUnreachable, "two.test");
        var isTestedEarly = next.IsCompleted;
        await ReportAsync(pool, id, ProxyOutcome.SiteUnreachable, "three.test");
        await next;

        // Assert
        isTestedEarly.Should().BeFalse();
        waiting.Current.Id.Should().Be(id);
        (await StateOfAsync(id)).IsAvailable.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Suspected_Proxy_It_Is_Tested_At_Once_And_Not_Blamed_Yet()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        SetTestPage();

        var checks = ActivatorUtilities.CreateInstance<ProxyChecks>(Host.Services);
        var pool = ActivatorUtilities.CreateInstance<ProxyPool>(Host.Services, checks);

        // Act
        await ReportAsync(pool, id, ProxyOutcome.Suspect);
        var tested = await checks.WaitingAsync(Ct).FirstAsync(Ct);

        // Assert
        tested.Id.Should().Be(id);
        (await StateOfAsync(id)).Health.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_New_Proxy_It_Is_Tested_In_The_Background()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var asked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var page = Site.NewHost().Answer("/ip", context =>
        {
            asked.TrySetResult();
            return SiteAnswers.Text("203.0.113.7")(context);
        });

        Settings.TestUrl = page.Url("/ip").AbsoluteUri;

        // Act
        await AddAsync(DetailsOf(proxy.Address));
        await asked.Task.WaitAsync(Ct);

        // Assert
        proxy.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_Proxies_That_Are_Never_Used_None_Is_Picked()
    {
        // Arrange
        await AddAsync(Proxy.Details);
        Settings.Use = ProxyPolicy.Never;

        // Act
        var picked = await PickAsync();

        // Assert
        picked.Should().BeNull();
    }

    // On a clock of its own, since the workers of both instances run on the shared one
    private ProxyHealthStorage StorageAt(DateTimeOffset time) =>
        ActivatorUtilities.CreateInstance<ProxyHealthStorage>(Host.Services, new FakeTimeProvider(time));
}
