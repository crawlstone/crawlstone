using Microsoft.AspNetCore.Components;

namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

public sealed class InvocationAssertions(JSRuntimeInvocation invocation)
{
    // The element a call to overlay.js went to, by the reference id read from the element before the act
    public JSRuntimeInvocation Targets(string? referenceId)
    {
        invocation.Arguments[0].Should().BeOfType<ElementReference>();
        ((ElementReference)invocation.Arguments[0]!).Id.Should().Be(referenceId);
        return invocation;
    }
}

public static class InvocationAssertionExtensions
{
    extension(JSRuntimeInvocation invocation)
    {
        public InvocationAssertions Assert => new(invocation);
    }
}
