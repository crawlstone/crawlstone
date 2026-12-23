using Microsoft.JSInterop;

namespace Crawlstone.Components.Secrets;

/// <summary>
/// Tells what a component's browser has shown for certain, and for as long as it takes to read. Blazor Server calls
/// <c>OnAfterRender</c> once the browser acknowledged a render, and both sides keep their order, so every click made
/// after the browser showed a render comes after its acknowledgement, and every one made before comes before it. The
/// component calls <see cref="RenderBegins"/> first in its markup, with what this render holds, and
/// <see cref="RenderShown"/> from <c>OnAfterRender</c>. Without a circuit nobody acknowledged anything, so the browser
/// is asked instead.
/// </summary>
internal sealed class RenderWatch<T>(IServiceProvider services, Action<T> shown, TimeSpan readingTime = default)
    : IDisposable
{
    private readonly BrowserEcho _browser = new(services.GetRequiredService<IJSRuntime>());

    private readonly BrowserLine? _line = services.GetService<BrowserLine>();

    // What each render held that the browser is still to acknowledge, the oldest first
    private readonly Queue<(T Content, bool IsNews)> _built = [];

    // News that is being read, and the newest that came meanwhile and takes a time of its own
    private readonly List<T> _news = [];

    private bool _isReading;

    private bool _isGone;

    public void RenderBegins(T content, bool isNews) => _built.Enqueue((content, isNews));

    /// <summary>The oldest render was shown; one that held news is told about once it could be read.</summary>
    public void RenderShown()
    {
        if (!_built.TryDequeue(out var render) || !render.IsNews || _news.Contains(render.Content)) return;

        if (_news.Count > 1) _news.RemoveAt(1);
        _news.Add(render.Content);

        if (!_isReading) _ = ReadAsync();
    }

    private async Task ReadAsync()
    {
        _isReading = true;

        while (_news.Count > 0 && !_isGone)
        {
            var content = _news[0];
            var isShown = await IsShownAsync();
            if (readingTime > TimeSpan.Zero) await Task.Delay(readingTime, services.GetRequiredService<TimeProvider>());
            if (_isGone) return;

            // Asked again after a while; without one the next render asks
            if (!isShown && readingTime > TimeSpan.Zero) continue;

            _news.RemoveAt(0);
            if (isShown) shown(content);
        }

        _isReading = false;
    }

    private Task<bool> IsShownAsync() =>
        _line is { IsOpen: true }
            ? Task.FromResult(true)
            : _browser.AnswersAsync();

    public void Dispose() => _isGone = true;
}
