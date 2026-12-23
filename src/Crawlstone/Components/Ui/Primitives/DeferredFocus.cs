namespace Crawlstone.Components.Ui.Primitives;

/// <summary>
/// Focus that waits until the browser shows its target. An <c>OnAfterRender</c> alone does not say so: over a slow line
/// it answers an older render, and Blazor holds further ones back while many are on their way. The component calls
/// <see cref="RenderBegins"/> first in its markup, <see cref="RenderShown"/> from <c>OnAfterRender</c>, and
/// <see cref="ApplyAsync"/> after that.
/// </summary>
internal sealed class DeferredFocus
{
    private int _begun;

    private int _shown;

    // The renders already begun when the focus was asked for, none of which need hold its target
    private int _before;

    private Func<ValueTask>? _focus;

    /// <summary>Moves the focus by this once a render that begins from here on is shown.</summary>
    public void Ask(Func<ValueTask> focus)
    {
        _focus = focus;
        _before = _begun;
    }

    public void RenderBegins() => _begun++;

    public void RenderShown() => _shown++;

    public ValueTask ApplyAsync()
    {
        if (_focus is not { } focus || _shown <= _before) return ValueTask.CompletedTask;

        _focus = null;
        return focus();
    }
}
