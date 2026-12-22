using Flint.Features.Content;
using Microsoft.Extensions.Logging.Abstractions;

namespace Flint.Tests.Features.Content.Support;

public static class ContentReaders
{
    public static ContentReader New(TimeProvider time, ContentLimitsStub? limits = null) =>
        new(limits ?? new ContentLimitsStub(), time, NullLogger<ContentReader>.Instance);
}
