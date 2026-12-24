namespace Crawlstone.Ui.Tests.Testing.Components;

// When a PartWrapper renders what it wraps: at once, once its load is done, after its first render or once shown
public enum WrapperRendering
{
    AtOnce,
    AfterLoading,
    AfterFirstRender,
    OnShow
}
