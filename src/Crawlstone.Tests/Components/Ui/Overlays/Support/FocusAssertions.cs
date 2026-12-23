using Microsoft.AspNetCore.Components;

namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

public sealed class FocusAssertions(BunitJSInterop interop)
{
    // The element focus went to last, by the reference id read from the element before the act
    public BunitJSInterop LastFocusOn(string? referenceId)
    {
        interop.FocusCalls.Should().NotBeEmpty();
        ((ElementReference)interop.FocusCalls[^1].Arguments[0]!).Id.Should().Be(referenceId);
        return interop;
    }
}

public static class FocusAssertionExtensions
{
    extension(BunitJSInterop interop)
    {
        public FocusAssertions Assert => new(interop);
    }
}
