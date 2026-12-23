using Microsoft.JSInterop;

namespace Flint.Components.Secrets;

/// <summary>
/// Tells what a component's browser has shown for certain. Blazor Server calls <c>OnAfterRender</c> once the browser
/// acknowledged a render, and both sides keep their order, so every click made after the browser showed a render comes
/// after its acknowledgement, and every one made before comes before it. The component calls
/// <see cref="RenderBegins"/> first in its markup, with what this render holds, and <see cref="RenderShown"/> from
/// <c>OnAfterRender</c>. Without a circuit nobody acknowledged anything, so the browser is asked instead.
/// </summary>
internal sealed class RenderWatch<T>(IServiceProvider services, Action<T> shown)
{
    private readonly BrowserEcho _browser = new(services.GetRequiredService<IJSRuntime>());

    private readonly BrowserLine? _line = services.GetService<BrowserLine>();

    // What each render held that the browser is still to acknowledge, the oldest first
    private readonly Queue<(T Content, bool IsNews)> _built = [];

    public void RenderBegins(T content, bool isNews) => _built.Enqueue((content, isNews));

    /// <summary>The oldest render was shown; one that held news is told about.</summary>
    public void RenderShown()
    {
        if (!_built.TryDequeue(out var render) || !render.IsNews) return;

        if (_line is { IsOpen: true }) shown(render.Content);
        else _ = AskAsync(render.Content);
    }

    private async Task AskAsync(T content)
    {
        var isAnswered = await _browser.AnswersAsync();
        if (isAnswered) shown(content);
    }
}
