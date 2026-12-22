using Flint.Features.Proxies.Health;
using Flint.Tests.Features.Proxies.Health.Support;
using Flint.Tests.Features.Proxies.Support;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Flint.Tests.Features.Proxies.Health;

public class ProxyHealthWriterTests(ProxiesFixture fixture) : ProxiesTestBase(fixture)
{
    // A writer and a log of its own, which neither the timer nor a page of the host touches
    private readonly ProxyHealthLog _log = new();

    private ProxyHealthWriter Writer =>
        field ??= ActivatorUtilities.CreateInstance<ProxyHealthWriter>(Host.Services, _log);

    [Fact]
    public async Task Given_A_Flush_Under_Way_Another_One_Returns_Only_Once_That_Is_Written()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        await using var gate = await CloseGateAsync();
        _log.Add(Failure(id));
        var running = Writer.FlushAsync(Ct);

        // Act
        var waiting = Writer.FlushAsync(Ct);
        var returnedEarly = waiting.IsCompleted;

        await gate.OpenAsync(Ct);
        await waiting;

        // Assert
        returnedEarly.Should().BeFalse();
        (await StateOfAsync(id)).Health!.Failures.Should().Be(1);
        await running;
    }

    [Fact]
    public async Task Given_A_Flush_Cut_Off_As_The_Host_Stops_Its_Changes_Are_Still_Written()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        await using var gate = await CloseGateAsync();
        using var cutOff = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        _log.Add(Failure(id));
        var running = Writer.FlushAsync(cutOff.Token);

        // Act
        var stopping = Writer.StopAsync(Ct);
        await cutOff.CancelAsync();
        await running;

        await gate.OpenAsync(Ct);
        await stopping;

        // Assert
        (await StateOfAsync(id)).Health!.Failures.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Flush_Under_Way_A_Cancelled_One_Stops_Waiting_And_Loses_Nothing()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        await using var gate = await CloseGateAsync();
        using var givenUp = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        _log.Add(Failure(id));
        var running = Writer.FlushAsync(Ct);
        _log.Add(Failure(id));
        var waiting = Writer.FlushAsync(givenUp.Token);

        // Act
        await givenUp.CancelAsync();
        await waiting.WaitAsync(Ct);
        var wasStillRunning = !running.IsCompleted;

        await gate.OpenAsync(Ct);
        await running;
        await Writer.FlushAsync(Ct);

        // Assert
        wasStillRunning.Should().BeTrue();
        (await StateOfAsync(id)).Health!.Failures.Should().Be(2);
    }

    private Task<HealthWriteGate> CloseGateAsync() =>
        HealthWriteGate.CloseAsync(Service<NpgsqlDataSource>(), Ct);

    private ProxyHealthChange Failure(Guid id) =>
        ProxyHealthChange.Failure(id, Now, "Can't be reached", isWrongPassword: false);
}
