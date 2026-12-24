using Alba;
using JasperFx;
using JasperFx.Events;
using Marten;
using Marten.Events;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Marten;
using Wolverine.Tracking;

namespace Crawlstone.Engine.Tests.Testing.Bases;

// The base of every host test; its class joins a collection or has a class fixture
public abstract class TestBase(FixtureBase fixture)
{
    public Guid AggregateId { get; } = Guid.CreateVersion7(fixture.Clock.GetUtcNow());

    public FixtureBase Fixture { get; } = fixture;

    public IAlbaHost Host => Fixture.Host;

    public TestDataCollection Data { get; } = new(TestFaker.ForCurrentTest());

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Events have the time of the fixture's clock, which stands still: without it what follows happens in the same moment
    protected void MomentPasses() => Fixture.Clock.Advance(TimeSpan.FromMilliseconds(1));

    protected async Task Given(params object[] events) => await Given(AggregateId, events);

    protected async Task Given(Guid aggregateId, params object[] events)
    {
        await using var session = NewSession();
        session.Events.Append(aggregateId, events);
        await session.SaveChangesAsync(Ct);
    }

    // Also waits until the daemon projected the events and Wolverine forwarded them, so a subscriber started next
    // never sees a late notification for its own seed data
    protected Task GivenForwarded(params object[] events) =>
        TrackActivity()
            .WaitForNonStaleDaemonDataAfterExecution(Timeouts.Projection)
            .ExecuteAndWaitAsync((IMessageContext _) => AppendAndCatchUpAsync(events));

    // Catching up inside the session makes it track what the forwarding subscription publishes meanwhile
    private async Task AppendAndCatchUpAsync(object[] events)
    {
        await Given(events);
        await WaitForNonStaleProjectionDataAsync();
    }

    protected async Task<IReadOnlyList<IEvent>> FetchStreamAsync() => await FetchStreamAsync(AggregateId);

    protected async Task<IReadOnlyList<IEvent>> FetchStreamAsync(Guid id)
    {
        await using var session = NewSession();
        return await session.Events.FetchStreamAsync(id, token: Ct);
    }

    protected async Task<T?> LoadAsync<T>(Guid id) where T : class
    {
        await using var session = NewSession();
        return await session.LoadAsync<T>(id, Ct);
    }

    // Marten throws on a store without events instead of returning, an empty store has nothing to catch up on
    protected async Task WaitForNonStaleProjectionDataAsync()
    {
        var statistics = await Host.DocumentStore().Advanced.FetchEventStoreStatistics(token: Ct);
        if (statistics.EventCount == 0) return;

        await Host.WaitForNonStaleProjectionDataAsync(Timeouts.Projection);
    }

    protected async Task<T?> WaitForDocumentAsync<T>() where T : class
    {
        await WaitForNonStaleProjectionDataAsync();
        return await LoadAsync<T>(AggregateId);
    }

    // The daemon catches up first, or a projection still in flight brings a deleted row back
    protected async Task WipeAsync<T>() where T : notnull
    {
        await WaitForNonStaleProjectionDataAsync();

        await using var session = NewSession();
        session.DeleteWhere<T>(_ => true);
        await session.SaveChangesAsync(Ct);
    }

    // Add .IgnoreMessageType<T>() for every message that retries forever without configuration no test provides
    protected TrackedSessionConfiguration TrackActivity() =>
        Host.TrackActivity()
            .Timeout(Timeouts.Tracked);

    protected Task<ITrackedSession> SendMessageAndWaitAsync<TCommand>(TCommand cmd) where TCommand : class =>
        TrackActivity()
            .DoNotAssertOnExceptionsDetected()
            .SendMessageAndWaitAsync(cmd);

    protected Task<ITrackedSession> InvokeMessageAndWaitAsync<TCommand>(TCommand cmd) where TCommand : class =>
        TrackActivity().InvokeMessageAndWaitAsync(cmd);

    protected async Task<(ITrackedSession Tracked, IScenarioResult Result)> TrackedHttpCall(Action<Scenario> configure)
    {
        IScenarioResult result = null!;
        Func<IMessageContext, Task> execute = async _ => result = await Host.Scenario(configure);
        var tracked = await TrackActivity().ExecuteAndWaitAsync(execute);

        return (tracked, result);
    }

    protected IDocumentSession NewSession() => Fixture.Host.Services
        .GetRequiredService<IDocumentStore>()
        .LightweightSession();
}
