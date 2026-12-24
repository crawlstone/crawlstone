using Crawlstone.Engine.Features.Content;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Engine.Tests.Features.Content.Support;

public static class ContentReaders
{
    public static ContentReader New(TimeProvider time, ContentLimitsStub? limits = null) =>
        new(limits ?? new ContentLimitsStub(), time, NullLogger<ContentReader>.Instance);
}
