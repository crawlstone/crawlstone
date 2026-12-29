using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Firecrawl.Jobs;

/// <summary>
/// Marks a job's status endpoint, which a WebSocket may watch.
/// </summary>
public sealed class WatchedJobAttribute(JobKind kind) : SocketKeyAttribute
{
    public JobKind Kind { get; } = kind;
}
