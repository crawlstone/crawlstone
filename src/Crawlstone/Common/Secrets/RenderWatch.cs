using Microsoft.JSInterop;

namespace Crawlstone.Common.Secrets;

// Tells what the browser has shown for certain; a component calls RenderBegins in markup, RenderShown after render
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

    // The oldest render was shown; one that held news is told about once it could be read
    public void RenderShown()
    {
        // Both sides keep their order, so a click made after a render showed arrives after its acknowledgement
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
