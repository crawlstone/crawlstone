namespace Crawlstone.Ui.Primitives.Focus;

/// <summary>
/// Focus that waits until the browser shows its target.
/// Call <see cref="RenderBegins"/> first in the markup, <see cref="RenderShown"/> from <c>OnAfterRender</c>.
/// Then call <see cref="ApplyAsync"/>.
/// </summary>
public sealed class DeferredFocus
{
    private int _begun;

    private int _shown;

    // The renders already begun when the focus was asked for, none of which need hold its target
    private int _before;

    private Func<ValueTask>? _focus;

    /// <summary>
    /// Moves the focus by this once a render that begins from here on is shown.
    /// </summary>
    public void Ask(Func<ValueTask> focus)
    {
        _focus = focus;
        _before = _begun;
    }

    // OnAfterRender alone does not say the target shows: over a slow line it answers an older render
    public void RenderBegins() => _begun++;

    public void RenderShown() => _shown++;

    public ValueTask ApplyAsync()
    {
        if (_focus is not { } focus || _shown <= _before) return ValueTask.CompletedTask;

        _focus = null;
        return focus();
    }
}
