using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Tests.Testing.Extensions;

// Reads what a component asked keyboard.js, set up with JSInterop.SetupModule(PreventedKeys.ModulePath)
public static class KeyboardExtensions
{
    extension(BunitJSModuleInterop keyboard)
    {
        // The keys kept from scrolling the page on the element, as its last registration set them
        public IReadOnlyList<string> PreventedKeysOn(string? referenceId) =>
            keyboard.Invocations
                .Where(invocation => invocation.Identifier == "preventKeys" && IsOn(invocation, referenceId))
                .Select(invocation => ((IEnumerable<string>)invocation.Arguments[1]!).ToList())
                .LastOrDefault() ?? [];

        public int RegistrationsOn(string? referenceId) =>
            keyboard.Invocations.Count(invocation =>
                invocation.Identifier == "preventKeys" && IsOn(invocation, referenceId));

        public bool IsReleased(string? referenceId) =>
            keyboard.Invocations.Any(invocation => invocation.Identifier == "release" && IsOn(invocation, referenceId));
    }

    private static bool IsOn(JSRuntimeInvocation invocation, string? referenceId) =>
        ((ElementReference)invocation.Arguments[0]!).Id == referenceId;
}
