using Marten;

namespace Crawlstone.Engine.Infrastructure.Critterstack.Persistence;

// The daemon still waits in real time
/// <summary>
/// Gives events their time from the injected clock, like all that is stored beside them.
/// </summary>
public sealed class EventClock(TimeProvider time) : IConfigureMarten
{
    public void Configure(IServiceProvider services, StoreOptions options) => options.Events.TimeProvider = time;
}
