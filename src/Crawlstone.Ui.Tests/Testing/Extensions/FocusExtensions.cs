using System.Runtime.CompilerServices;
using AngleSharp.Dom;
using Crawlstone.Ui.Forms.TextInputs;
using Crawlstone.Ui.Foundations.Buttons;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Tests.Testing.Extensions;

public static class FocusExtensions
{
    // The identifier ElementReference.FocusAsync calls, which bUnit records like any other JS call
    private const string FocusIdentifier = "Blazor._internal.domWrapper.focus";

    // bUnit writes an element's reference id only into the render that created it, so a test reads it before it acts
    extension(IElement element)
    {
        public string? ReferenceId => element.GetAttribute("blazor:elementReference");
    }

    // Whatever renders again by itself, such as a page whose list arrives, leaves no time for that: ask the component
    extension(IRenderedComponent<Button> button)
    {
        public string ReferenceId => ElementOf(button.Instance).Id;
    }

    extension(IRenderedComponent<Input> input)
    {
        public string ReferenceId => ControlOf(input.Instance).Id;
    }

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_element")]
    private static extern ref ElementReference ElementOf(Button button);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_control")]
    private static extern ref ElementReference ControlOf(Input input);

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
