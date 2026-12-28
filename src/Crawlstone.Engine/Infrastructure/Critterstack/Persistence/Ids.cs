namespace Crawlstone.Engine.Infrastructure.Critterstack.Persistence;

/// <summary>
/// Creates stream and document ids: version 7 Guids on the injected clock.
/// </summary>
public sealed class Ids(TimeProvider time)
{
    public Guid New() => Guid.CreateVersion7(time.GetUtcNow());
}
