using JasperFx.Metadata;

namespace Crawlstone.Engine.Tests.Infrastructure.Blobs.Support;

// A document whose save returns its version, which Marten reads from the next row of the batch
public sealed class VersionedNote : IVersioned
{
    public Guid Id { get; set; }

    public Guid Version { get; set; }
}
