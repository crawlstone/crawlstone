using Flint.Features.Proxies;
using Flint.Features.Proxies.Checking;
using Flint.Features.Proxies.Health;
using Flint.Features.Proxies.Importing;
using Flint.Tests.Features.Proxies.Checking.Support;
using Flint.Tests.Features.Proxies.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Proxies.Checking;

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
    public async Task Given_A_Proxy_Whose_Test_Has_Begun_It_Can_Be_Queued_Again()
    {
        // Arrange
        SetTestPage();
        Checks.Enqueue(_first);
        await WaitingAsync(Checks, 1);

        // Act
        Checks.Enqueue(_first);

        // Assert
        (await WaitingAsync(Checks, 1)).Should().Equal(_first);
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
    public async Task Given_Many_Proxies_To_Test_Fifty_Run_At_The_Same_Time()
    {
        // Arrange
        await ImportAsync(count: 60);
        SetTestPage();
        var tester = new HeldTester(expected: 50);
        var checks = CreateChecks(tester);
        using var worker = ActivatorUtilities.CreateInstance<ProxyCheckWorker>(Host.Services, checks);
        checks.EnqueueImported((await Proxies.ListAsync(Ct)).Select(state => state.Proxy.Id));

        // Act
        await worker.StartAsync(Ct);
        await tester.Reached.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        var running = tester.Running;
        tester.Release();
        await worker.StopAsync(Ct);

        // Assert
        running.Should().Be(50);
    }

    private ProxyChecks CreateChecks(params object[] parts) =>
        ActivatorUtilities.CreateInstance<ProxyChecks>(Host.Services, parts);

    private static async Task<IReadOnlyList<Guid>> WaitingAsync(ProxyChecks checks, int count) =>
        await checks
            .WaitingAsync(Ct)
            .Take(count)
            .ToListAsync(Ct)
            .AsTask()
            .WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

    private Task ImportAsync(int count)
    {
        var lines = Enumerable
            .Range(1, count)
            .Select(number => $"proxy-{number}.test:8080");

        return Proxies.ImportAsync(ProxyList.Parse(string.Join('\n', lines)), Member, Ct);
    }

    private async Task RestAllAsync()
    {
        var states = await Proxies.ListAsync(Ct);
        await using var session = NewSession();
        session.StoreObjects(states.Select(state => new ProxyHealth(state.Proxy.Id) { RestUntil = Now }));
        await session.SaveChangesAsync(Ct);
    }
}
