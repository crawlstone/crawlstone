using Crawlstone.Ui.Primitives.Keyboard;
using Crawlstone.Ui.Primitives.Pointer;
using Crawlstone.Ui.Tests.Foundations.Support;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Tests.Primitives.Support;

// The primitives have no components of their own; their tests render foundation components and owners of parts
public abstract class PrimitivesTestBase : ComponentTestBase
{
    protected FoundationsTestData Foundations => Data.Foundations;

    protected PrimitivesTestData Primitives => Data.Primitives;

    // A page that writes the owner around the parts on every render, named by the catalog
    protected IRenderedComponent<PartsPage> RenderParts(PartsOwner owner, RenderFragment<PartsPage> parts) =>
        Render<PartsPage>(page => page
            .Add(parameter => parameter.Owner, owner)
            .Add(parameter => parameter.Label, Primitives.OwnerLabel)
            .Add(parameter => parameter.Parts, parts));

    // keyboard.js as PreventedKeys loads it; loose, since a test that renders nothing never sets the interop up
    protected BunitJSModuleInterop SetUpKeyboard()
    {
        var keyboard = JSInterop.SetupModule(PreventedKeys.ModulePath);
        keyboard.Mode = JSRuntimeMode.Loose;
        return keyboard;
    }

    protected BunitJSModuleInterop SetUpPointer()
    {
        var pointer = JSInterop.SetupModule(PointerHighlight.ModulePath);
        pointer.Mode = JSRuntimeMode.Loose;
        return pointer;
    }
}
