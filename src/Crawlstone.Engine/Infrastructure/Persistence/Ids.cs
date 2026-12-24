namespace Crawlstone.Engine.Infrastructure.Persistence;

// Stream and document ids: version 7 Guids on the injected clock, so tests can pin them
public sealed class Ids(TimeProvider time)
{
    public Guid New() => Guid.CreateVersion7(time.GetUtcNow());
}
