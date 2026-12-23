using Crawlstone.Components.Ui.Primitives;
using Microsoft.JSInterop;

namespace Crawlstone.Tests.Testing.Extensions;

// What pointer.js was given, set up with JSInterop.SetupModule(PointerHighlight.ModulePath)
internal static class PointerExtensions
{
    extension(BunitJSModuleInterop pointer)
    {
        // What the script calls as the pointer moves over the list watched last
        public PointerTarget Target =>
            ((DotNetObjectReference<PointerTarget>)pointer.Invocations["watch"][^1].Arguments[1]!).Value;
    }
}
