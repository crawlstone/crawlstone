using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Features.Proxies.Health;
using Crawlstone.Engine.Features.Proxies.Importing;
using Crawlstone.Engine.Features.Proxies.Selection;
using Crawlstone.Engine.Tests.Features.Proxies.Checking.Support;
using Crawlstone.Engine.Tests.Features.Proxies.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Proxies.Checking;

public class ProxyChecksTests(ProxiesFixture fixture) : ProxiesTestBase(fixture)
{
    private readonly Guid _first = Guid.CreateVersion7(fixture.Clock.GetUtcNow());

    private readonly Guid _second = Guid.CreateVersion7(fixture.Clock.GetUtcNow());

    // Queues of their own, which no worker of the hosts empties
    private ProxyChecks Checks => field ??= CreateChecks();

    [Fact]
    public async Task Given_A_Proxy_That_Waits_For_Its_Test_It_Is_Not_Queued_Again()
    {
        // Arrange
        SetTestPage();

        // Act
        Checks.Enqueue(_first);
        Checks.Enqueue(_first);
        Checks.Enqueue(_second);

        // Assert
        (await WaitingAsync(Checks, 2)).Should().Equal(_first, _second);
    }

    [Fact]
    public async Task Given_Many_Suspicions_At_Once_The_Proxy_Is_Tested_Once_And_Rests_Once()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        SetTestPage();
        Settings.FailuresToRest = 1;
        var tester = new HeldTester(expected: 1)
        {
            Outcome = ProxyTestOutcome.Failed
        };

        var checks = CreateChecks(tester);
        checks.Suspect(id);
        var testing = RunNextAsync(checks, Ct);
        await tester.Reached.WaitAsync(Ct);

        // Act
        Parallel.For(0, 20, _ => checks.Suspect(id));
        tester.Release();
        await testing;

        checks.Suspect(id);
        await RunNextAsync(checks, Ct);

        // Assert
        var state = await StateOfAsync(id);
        tester.Started.Should().Be(1);
        state.Health!.Rests.Should().Be(1);
        state.Health.RestUntil.Should().Be(Now.AddMinutes(Settings.RestMinutes));
    }

    [Fact]
    public async Task Given_A_Proxy_That_Rests_Another_Instance_Does_Not_Test_It_On_A_Suspicion()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        await FailAsync(id, times: 3);
        SetTestPage();
        var tester = new HeldTester(expected: 1);
        var other = CreateChecks(tester, OtherService<ProxyHealthStorage>(), OtherService<ProxyHealthWriter>());
        tester.Release();

        // Act
        other.Suspect(id);
        await RunNextAsync(other, Ct);

        // Assert
        tester.Started.Should().Be(0);
        (await StateOfAsync(id)).IsAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Suspicions_All_The_Time_On_Two_Instances_The_Proxy_Is_Tested_Twice_A_Minute()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        SetTestPage();
        var clock = new FakeTimeProvider(Now);
        var tester = new HeldTester(expected: 1);
        ProxyChecks[] instances = [CreateChecksAt(clock, tester), CreateChecksAt(clock, tester)];
        tester.Release();

        // Act
        for (var second = 0; second < 60; second += 5)
        {
            foreach (var checks in instances)
            {
                checks.Suspect(id);
                await RunNextAsync(checks, Ct);
            }

            clock.Advance(TimeSpan.FromSeconds(5));
        }

        // Assert
        tester.Started.Should().Be(2);
    }

    [Theory]
    [InlineData(ProxyTestOutcome.Failed, 10)]
    [InlineData(ProxyTestOutcome.WrongPassword, 60)]
    public async Task Given_A_Dead_Proxy_One_Suspicion_Brings_It_To_Its_Rest_Without_Another_Page(
        ProxyTestOutcome outcome, int minutes)
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        SetTestPage();
        var clock = new FakeTimeProvider(Now);
        var tester = new HeldTester(expected: 1)
        {
            Outcome = outcome
        };

        var checks = CreateChecksAt(clock, tester);
        using var worker = ActivatorUtilities.CreateInstance<ProxyCheckWorker>(Host.Services, checks);
        tester.Release();

        // Act
        checks.Suspect(id);
        await RunNextAsync(checks, Ct);
        var first = await StateOfAsync(id);

        for (var round = 0; round < 2; round++)
        {
            clock.Advance(ProxyCheckWorker.Interval);
            await worker.WakeAsync(Ct);
            await RunNextAsync(checks, Ct);
        }

        // Assert
        var state = await StateOfAsync(id);
        first.IsAvailable.Should().BeTrue();
        tester.Started.Should().Be(3);
        state.Health!.RestUntil.Should().Be(clock.GetUtcNow().AddMinutes(minutes));
    }

    [Theory]
    [InlineData(ProxyOutcome.Worked)]
    [InlineData(ProxyOutcome.Unreachable)]
    public async Task Given_A_Suspicion_That_Is_Settled_No_Further_Test_Is_Queued(ProxyOutcome outcome)
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        SetTestPage();
        var clock = new FakeTimeProvider(Now);
        var tester = new HeldTester(expected: 1)
        {
            Outcome = ProxyTestOutcome.Failed
        };

        var checks = CreateChecksAt(clock, tester);
        tester.Release();
        checks.Suspect(id);
        await RunNextAsync(checks, Ct);

        // Act
        await ReportAsync(Pool, id, outcome);
        await ReportAsync(Pool, id, outcome);
        await Service<ProxyHealthWriter>().FlushAsync(Ct);
        clock.Advance(ProxyCheckWorker.Interval);

        await checks.EnqueueSuspectedAsync(Ct);
        checks.Enqueue(_second);

        // Assert
        (await WaitingAsync(checks, 1)).Should().Equal(_second);
    }

    [Fact]
    public async Task Given_A_Removed_Proxy_A_Suspicion_Leaves_No_Health()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        await Proxies.RemoveAsync(id, Member, Ct);
        SetTestPage();
        var checks = CreateChecks();

        // Act
        checks.Suspect(id);
        await RunNextAsync(checks, Ct);

        // Assert
        (await LoadAsync<ProxyHealth>(id)).Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Suspected_Proxy_Whose_Rest_Is_Over_Its_Test_Takes_Place()
    {
        // Arrange
        await ImportAsync(count: 1);
        await RestAllAsync();
        SetTestPage();
        var id = (await Proxies.ListAsync(Ct))[0].Proxy.Id;
        var tester = new HeldTester(expected: 1);
        var checks = CreateChecks(tester);
        tester.Release();

        // Act
        checks.Suspect(id);
        await checks.EnqueueRestedAsync(Ct);
        checks.Suspect(id);
        await RunNextAsync(checks, Ct);

        // Assert
        tester.Started.Should().Be(1);
        (await StateOfAsync(id)).IsAvailable.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Proxy_Changed_During_Its_Test_It_Is_Tested_Again_After_It()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        SetTestPage();
        var tester = new HeldTester(expected: 1);
        var checks = CreateChecks(tester);
        checks.Enqueue(id);
        var testing = RunNextAsync(checks, Ct);
        await tester.Reached.WaitAsync(Ct);

        // Act
        checks.Enqueue(id);
        checks.Enqueue(_second);
        var during = await WaitingAsync(checks, 1);

        tester.Release();
        await testing;
        var after = await WaitingAsync(checks, 1);

        // Assert
        during.Should().Equal(_second);
        after.Should().Equal(id);
    }

    [Fact]
    public async Task Given_A_Member_Who_Tests_A_Proxy_A_Suspicion_Adds_No_Test_Beside_It()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        SetTestPage();
        var tester = new HeldTester(expected: 1);
        var checks = CreateChecks(tester);
        var testing = checks.RunAsync(id, Ct);
        await tester.Reached.WaitAsync(Ct);

        // Act
        checks.Suspect(id);
        checks.Suspect(_second);
        var waiting = await WaitingAsync(checks, 1);

        tester.Release();
        await testing;

        // Assert
        waiting.Should().Equal(_second);
    }

    [Fact]
    public async Task Given_A_Proxy_That_Waits_When_A_Member_Tests_It_Its_Turn_Comes_After_That_Test()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        SetTestPage();
        var tester = new HeldTester(expected: 1);
        var checks = CreateChecks(tester);
        checks.Enqueue(id);
        checks.Enqueue(_second);
        var testing = checks.RunAsync(id, Ct);
        await tester.Reached.WaitAsync(Ct);

        // Act
        var during = await WaitingAsync(checks, 1);
        tester.Release();
        await testing;
        var after = await WaitingAsync(checks, 1);

        // Assert
        during.Should().Equal(_second);
        after.Should().Equal(id);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Test_That_Ended_Without_A_Result_The_Proxy_Can_Be_Tested_Again(bool isCancelled)
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        SetTestPage();
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var tester = new HeldTester(expected: 1);
        var checks = CreateChecks(tester);
        checks.Suspect(id);
        var testing = RunNextAsync(checks, stopping.Token);
        await tester.Reached.WaitAsync(Ct);

        // Act
        if (isCancelled) await stopping.CancelAsync();
        if (!isCancelled) tester.Fail();
        var failure = await Record.ExceptionAsync(() => testing);
        checks.Suspect(id);

        // Assert
        failure.Should().NotBeNull();
        (await WaitingAsync(checks, 1)).Should().Equal(id);
    }

    [Fact]
    public async Task Given_An_Import_That_Waits_Another_Proxy_Goes_First()
    {
        // Arrange
        SetTestPage();
        Checks.EnqueueImported([_first, _second]);

        // Act
        Checks.Enqueue(_second);

        // Assert
        (await WaitingAsync(Checks, 2)).Should().Equal(_second, _first);
    }

    [Fact]
    public async Task Given_More_Rested_Proxies_Than_One_Instance_Tests_Soon_The_Other_Takes_The_Rest()
    {
        // Arrange
        await ImportAsync(count: 150);
        await RestAllAsync();
        SetTestPage();
        var other = CreateChecks();

        // Act
        await Checks.EnqueueRestedAsync(Ct);
        await Checks.EnqueueRestedAsync(Ct);
        await other.EnqueueRestedAsync(Ct);

        // Assert
        var here = await WaitingAsync(Checks, 100);
        var there = await WaitingAsync(other, 50);
        here.Concat(there).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task Given_An_Instance_That_Ended_After_An_Import_Another_One_Runs_Its_Tests_Once()
    {
        // Arrange
        SetTestPage();
        var list = ProxyList.Parse("proxy-1.test:8080\nproxy-2.test:8080");
        await ProxiesOf(CreateChecks()).ImportAsync(list, Member, Ct);
        var clock = new FakeTimeProvider(Fixture.Clock.GetUtcNow());
        var tester = new HeldTester(expected: 2);
        var other = CreateChecksAt(clock, tester);
        tester.Release();

        // Act
        var early = await HealthAt(clock).TakeOwedAsync(10, Ct);
        clock.Advance(TimeSpan.FromMinutes(2));
        await other.EnqueueOwedAsync(Ct);
        await RunNextAsync(other, Ct);
        await RunNextAsync(other, Ct);
        clock.Advance(TimeSpan.FromHours(1));

        // Assert
        early.Should().BeEmpty();
        (await HealthAt(clock).TakeOwedAsync(10, Ct)).Should().BeEmpty();
        tester.Started.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Large_Import_Another_Instance_Leaves_It_The_Time_For_Its_Tests()
    {
        // Arrange
        SetTestPage();
        await ImportAsync(count: 100, ProxiesOf(CreateChecks()));
        var clock = new FakeTimeProvider(Fixture.Clock.GetUtcNow().AddMinutes(2).AddSeconds(-1));

        // Act
        var early = await HealthAt(clock).TakeOwedAsync(100, Ct);
        clock.Advance(TimeSpan.FromSeconds(1));
        var first = await HealthAt(clock).TakeOwedAsync(100, Ct);
        clock.Advance(TimeSpan.FromSeconds(30));
        var second = await HealthAt(clock).TakeOwedAsync(100, Ct);

        // Assert
        early.Should().BeEmpty();
        first.Should().HaveCount(50);
        second.Should().HaveCount(50);
        first.Concat(second).Should().OnlyHaveUniqueItems();
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Given_An_Import_That_Waits_Only_A_Change_Has_It_Tested_In_Any_Case(bool changes, bool isOwed)
    {
        // Arrange
        SetTestPage();
        Checks.EnqueueImported([_first]);

        // Act
        if (changes) Checks.Enqueue(_first);
        else Checks.Suspect(_first);

        // Assert
        var check = await Checks
            .WaitingAsync(Ct)
            .FirstAsync(Ct)
            .AsTask()
            .WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        check.IsOwed.Should().Be(isOwed);
    }

    [Fact]
    public async Task Given_An_Imported_Proxy_That_Another_Instance_Tested_First_It_Is_Not_Tested_Again()
    {
        // Arrange
        SetTestPage();
        var tester = new HeldTester(expected: 1);
        var checks = CreateChecks(tester);
        tester.Release();
        await ImportAsync(count: 1, ProxiesOf(checks));
        var id = (await Proxies.ListAsync(Ct))[0].Proxy.Id;
        var elsewhere = new HeldTester(expected: 1) { Outcome = ProxyTestOutcome.Failed };
        elsewhere.Release();
        await CreateChecks(elsewhere).RunAsync(id, Ct);

        // Act
        await RunNextAsync(checks, Ct);

        // Assert
        tester.Started.Should().Be(0);
        (await StateOfAsync(id)).Health!.Rests.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Test_That_Can_Not_Tell_It_Is_No_Longer_Owed()
    {
        // Arrange
        SetTestPage();
        var tester = new HeldTester(expected: 1) { Outcome = ProxyTestOutcome.Unknown };
        var checks = CreateChecks(tester);
        tester.Release();
        await ImportAsync(count: 1, ProxiesOf(checks));

        // Act
        await RunNextAsync(checks, Ct);

        // Assert
        var later = new FakeTimeProvider(Fixture.Clock.GetUtcNow().AddHours(1));
        tester.Started.Should().Be(1);
        (await HealthAt(later).TakeOwedAsync(1, Ct)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("add")]
    [InlineData("change")]
    [InlineData("enable")]
    public async Task Given_A_New_Or_Different_Proxy_Its_Test_Is_Owed(string change)
    {
        // Arrange
        var proxies = ProxiesOf(CreateChecks());
        if (change is "add") SetTestPage();
        var id = await proxies.AddAsync(Proxy.Details, Member, Ct);
        if (change is "enable") await proxies.DisableAsync(id, Member, Ct);
        var added = await LoadAsync<ProxyEndpoint>(id);
        SetTestPage();

        // Act
        if (change is "change") await proxies.ChangeAsync(added!, Proxy.Details.Updated, Member, Ct);
        if (change is "enable") await proxies.EnableAsync(id, Member, Ct);

        // Assert
        var later = new FakeTimeProvider(Fixture.Clock.GetUtcNow().AddMinutes(2));
        var taken = await Task.WhenAll(HealthAt(later).TakeOwedAsync(1, Ct), HealthAt(later).TakeOwedAsync(1, Ct));
        taken.SelectMany(ids => ids).Should().Equal(id);
    }

    [Fact]
    public async Task Given_A_Proxy_Changed_During_Its_Test_Another_One_Is_Owed()
    {
        // Arrange
        SetTestPage();
        var clock = new FakeTimeProvider(Fixture.Clock.GetUtcNow());
        var tester = new HeldTester(expected: 1);
        var checks = CreateChecksAt(clock, tester);
        var proxies = ProxiesOf(checks);
        var id = await proxies.AddAsync(Proxy.Details, Member, Ct);
        var added = await LoadAsync<ProxyEndpoint>(id);
        var testing = RunNextAsync(checks, Ct);
        await tester.Reached.WaitAsync(Ct);
        MomentPasses();
        await proxies.ChangeAsync(added!, Proxy.Details.Updated, Member, Ct);

        // Act
        tester.Release();
        await testing;

        // Assert
        (await LoadAsync<ProxyHealth>(id))!.TestOwedSince.Should().Be(Fixture.Clock.GetUtcNow());
    }

    [Fact]
    public async Task Given_Many_Proxies_To_Test_Fifty_Run_At_The_Same_Time()
    {
        // Arrange
        SetTestPage();
        var tester = new HeldTester(expected: 50);
        var checks = CreateChecks(tester);
        await ImportAsync(count: 60, ProxiesOf(checks));
        using var worker = ActivatorUtilities.CreateInstance<ProxyCheckWorker>(Host.Services, checks);

        // Act
        await worker.StartAsync(Ct);
        await tester.Reached.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        var running = tester.Started;
        tester.Release();
        await worker.StopAsync(Ct);

        // Assert
        running.Should().Be(50);
    }

    private ProxyChecks CreateChecks(params object[] parts) =>
        ActivatorUtilities.CreateInstance<ProxyChecks>(Host.Services, parts);

    // With all that reads the time on one clock, which moves without waking the workers of the hosts
    private ProxyChecks CreateChecksAt(FakeTimeProvider clock, HeldTester tester)
    {
        var log = new ProxyHealthLog();
        var storage = HealthAt(clock);
        var writer = ActivatorUtilities.CreateInstance<ProxyHealthWriter>(Host.Services, log, storage, clock);

        return CreateChecks(tester, clock, log, storage, writer);
    }

    private ProxyHealthStorage HealthAt(FakeTimeProvider clock) =>
        ActivatorUtilities.CreateInstance<ProxyHealthStorage>(Host.Services, clock);

    private ProxyAdministration ProxiesOf(ProxyChecks checks) =>
        ActivatorUtilities.CreateInstance<ProxyAdministration>(Host.Services, checks);

    private static async Task<IReadOnlyList<Guid>> WaitingAsync(ProxyChecks checks, int count) =>
        await checks
            .WaitingAsync(Ct)
            .Take(count)
            .Select(check => check.Id)
            .ToListAsync(Ct)
            .AsTask()
            .WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

    // What the worker does with the next one
    private static async Task RunNextAsync(ProxyChecks checks, CancellationToken stopping)
    {
        var next = await checks
            .WaitingAsync(Ct)
            .FirstAsync(Ct)
            .AsTask()
            .WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

        await checks.RunWaitingAsync(next, stopping);
    }

    private Task ImportAsync(int count, ProxyAdministration? proxies = null)
    {
        var lines = Enumerable
            .Range(1, count)
            .Select(number => $"proxy-{number}.test:8080");

        return (proxies ?? Proxies).ImportAsync(ProxyList.Parse(string.Join('\n', lines)), Member, Ct);
    }

    private async Task RestAllAsync()
    {
        var states = await Proxies.ListAsync(Ct);
        await using var session = NewSession();
        session.StoreObjects(states.Select(state => new ProxyHealth(state.Proxy.Id) { RestUntil = Now }));
        await session.SaveChangesAsync(Ct);
    }
}
