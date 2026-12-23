using Crawlstone.Components.Ui.Primitives;

namespace Crawlstone.Components.Ui.Overlays;

/// <summary>
/// Puts short notifications up in the page's <see cref="ToastRegion"/>. Each leaves by itself after five seconds, a
/// time that stands still while the pointer or keyboard focus is on the toasts. <c>AddUi()</c> registers it.
/// </summary>
public sealed class ToastService(TimeProvider time) : IDisposable
{
    /// <summary>The longest title a toast takes, in characters (ui-rules §4).</summary>
    public const int MaxTitleLength = 80;

    // Sonner shows a toast for four seconds; one more leaves time for the reason under the title
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(5);

    private readonly Lock _lock = new();

    private readonly List<ShownToast> _shown = [];

    // The regions on the page in the order they came; the last shows the toasts, see Shows
    private readonly List<ToastRegion> _regions = [];

    private bool _paused;

    /// <summary>Raised after a toast came or went, on whatever thread its timer ran.</summary>
    public event Action? Changed;

    /// <summary>The toasts up now, the oldest first.</summary>
    public IReadOnlyList<ToastMessage> Toasts
    {
        get
        {
            lock (_lock)
            {
                return [.. _shown.Select(shown => shown.Toast)];
            }
        }
    }

    /// <summary>
    /// Puts a toast up: a title of at most <see cref="MaxTitleLength"/> characters, throwing on a longer one, and an
    /// optional one-line reason, tone and action.
    /// </summary>
    public ToastMessage Show(
        string title,
        string? description = null,
        Tone tone = Tone.Neutral,
        ToastAction? action = null)
    {
        EnsureTitle(title);

        var toast = new ToastMessage(title, description, tone, action);
        PutUp(toast, new ToastCountdown(time, Lifetime, () => Dismiss(toast)));

        return toast;
    }

    /// <summary>Puts a toast up as <see cref="Show"/> does, which stays until it is dismissed.</summary>
    public ToastMessage ShowPersistent(
        string title,
        string? description = null,
        Tone tone = Tone.Neutral,
        ToastAction? action = null)
    {
        EnsureTitle(title);

        var toast = new ToastMessage(title, description, tone, action);
        PutUp(toast, countdown: null);

        return toast;
    }

    private void PutUp(ToastMessage toast, ToastCountdown? countdown)
    {
        lock (_lock)
        {
            _shown.Add(new ShownToast(toast, countdown));
            if (!_paused) countdown?.Start();
        }

        Changed?.Invoke();
    }

    /// <summary>Takes a toast down before its time is up; one that is gone already stays gone.</summary>
    public void Dismiss(ToastMessage toast)
    {
        lock (_lock)
        {
            var shown = _shown.Find(entry => entry.Toast == toast);
            if (shown is null) return;

            _shown.Remove(shown);
            shown.Countdown?.Dispose();
        }

        Changed?.Invoke();
    }

    /// <summary>Whether a region is on the page; an open modal dialog hosts a region of its own only then.</summary>
    internal bool HasRegion
    {
        get
        {
            lock (_lock)
            {
                return _regions.Count > 0;
            }
        }
    }

    internal void Attach(ToastRegion region)
    {
        lock (_lock)
        {
            _regions.Add(region);
        }

        Changed?.Invoke();
    }

    internal void Detach(ToastRegion region)
    {
        lock (_lock)
        {
            _regions.Remove(region);
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// Whether the region shows the toasts: the one that came last does, the region inside the newest open modal
    /// dialog, since a modal makes everything outside it inert, a popover above it included, else the page's own.
    /// </summary>
    internal bool Shows(ToastRegion region)
    {
        lock (_lock)
        {
            return _regions.Count > 0 && _regions[^1] == region;
        }
    }

    // The pointer or focus came onto the toasts: every one keeps the time it has left, a new one waits as well
    internal void Pause()
    {
        lock (_lock)
        {
            if (_paused) return;

            _paused = true;
            _shown.ForEach(shown => shown.Countdown?.Pause());
        }
    }

    internal void Resume()
    {
        lock (_lock)
        {
            if (!_paused) return;

            _paused = false;
            _shown.ForEach(shown => shown.Countdown?.Start());
        }
    }

    private static void EnsureTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        if (title.Length <= MaxTitleLength) return;

        throw new ArgumentException(
            $"A toast's title takes at most {MaxTitleLength} characters (ui-rules §4), not {title.Length}.",
            nameof(title));
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _shown.ForEach(shown => shown.Countdown?.Dispose());
            _shown.Clear();
        }
    }

    // A toast and the time it has left, which only the service sees; a persistent toast has no countdown
    private sealed record ShownToast(ToastMessage Toast, ToastCountdown? Countdown);
}
