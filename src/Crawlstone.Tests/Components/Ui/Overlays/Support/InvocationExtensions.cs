using Microsoft.AspNetCore.Components;

namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

public static class InvocationExtensions
{
    extension(JSRuntimeInvocation invocation)
    {
        // The element a call went to, for one that rendered again since: bUnit writes its reference id only once
        public string TargetId => ((ElementReference)invocation.Arguments[0]!).Id;
    }
}
