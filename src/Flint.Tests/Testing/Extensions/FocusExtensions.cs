using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;

namespace Flint.Tests.Testing.Extensions;

public static class FocusExtensions
{
    // The identifier ElementReference.FocusAsync calls, which bUnit records like any other JS call
    private const string FocusIdentifier = "Blazor._internal.domWrapper.focus";

    // bUnit writes an element's reference id only into the render that created it, so a test reads it before it acts
    extension(IElement element)
    {
        public string? ReferenceId => element.GetAttribute("blazor:elementReference");
    }

    extension(BunitJSInterop interop)
    {
        public string FocusedReferenceId => ((ElementReference)interop.VerifyFocusAsyncInvoke().Arguments[0]!).Id;

        // Only the focus moves, since a component may make other JS calls (keyboard.js) on every render
        public IReadOnlyList<JSRuntimeInvocation> FocusCalls =>
            [
                .. interop.Invocations
                    .Where(invocation => invocation.Identifier == FocusIdentifier)
            ];
    }
}
