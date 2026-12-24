using Marten;

namespace Crawlstone.Engine.Infrastructure.Persistence;

// Events get their time from the injected clock, like all that is stored beside them; the daemon waits in real time
public sealed class EventClock(TimeProvider time) : IConfigureMarten
{
    public void Configure(IServiceProvider services, StoreOptions options) => options.Events.TimeProvider = time;
}
