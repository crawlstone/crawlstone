using Crawlstone.Ui.Primitives.Pointer;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Tests.Testing.Extensions;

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
