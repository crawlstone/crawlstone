using Bunit.Rendering;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Tests.Testing.Bases;

// The base of every component test: the data catalog, the token, and services registered right before the first render
public abstract class ComponentTestBase : BunitContext
{
    private bool _servicesInitialized;

    static ComponentTestBase() => DefaultWaitTimeout = Timeouts.Render;

    public TestDataCollection Data { get; } = new(TestFaker.ForCurrentTest());

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Runs once, right before the first render, so a test can still register services in Arrange
    protected virtual void InitializeComponentServices()
    {
    }

    protected static RenderFragment Text(string text) => builder => builder.AddContent(0, text);

    // Fragments each at a place of its own, as markup with an @if writes them: a null one is left out
    protected static RenderFragment AtPlaces(params RenderFragment?[] parts) =>
        builder =>
        {
            for (var place = 0; place < parts.Length; place++)
            {
                if (parts[place] is { } part) builder.AddContent(place, part);
            }
        };

    public override IRenderedComponent<TComponent> Render<TComponent>(RenderFragment renderFragment)
    {
        EnsureComponentServices();
        return base.Render<TComponent>(renderFragment);
    }

    public override IRenderedComponent<ContainerFragment> Render(RenderFragment renderFragment)
    {
        EnsureComponentServices();
        return base.Render(renderFragment);
    }

    private void EnsureComponentServices()
    {
        if (_servicesInitialized) return;

        _servicesInitialized = true;
        InitializeComponentServices();

        // Both resolve services, so they come after every registration
        JSInterop.Mode = JSRuntimeMode.Loose;
        SetRendererInfo(new RendererInfo(rendererName: "Server", isInteractive: true));
    }
}
