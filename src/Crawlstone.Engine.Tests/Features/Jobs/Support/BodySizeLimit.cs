using Microsoft.AspNetCore.Http.Features;

namespace Crawlstone.Engine.Tests.Features.Jobs.Support;

// What Kestrel lets a body have; the test server has no such limit of its own
public sealed class BodySizeLimit : IHttpMaxRequestBodySizeFeature
{
    public bool IsReadOnly => false;

    public long? MaxRequestBodySize { get; set; }
}
