using Crawlstone.Engine.Content.Pipeline;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Engine.Tests.Content.Support;

public static class ContentReaders
{
    public static ContentReader New(TimeProvider time, ContentLimitsStub? limits = null) =>
        new(limits ?? new ContentLimitsStub(), time, NullLogger<ContentReader>.Instance);
}
