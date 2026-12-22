using Microsoft.AspNetCore.Components;

namespace Flint.Components.Ui.Forms;

/// <summary>
/// The search field of a list filtered by what its URL or query holds. It hands the text on once the typing pauses,
/// and a value coming back to it never overwrites newer typing; any other new value, as a link sets it, shows.
/// Further attributes land on the input.
/// </summary>
public partial class FilterInput
{
    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(300);

    // What was handed on and has not come back as Value, oldest first
    private readonly Queue<string?> _unanswered = [];

    private CancellationTokenSource? _pause;

    private string? _text;

    private string? _seen;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    /// <summary>What the list is filtered by; null and empty are the same.</summary>
    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    [Parameter]
    public string? Placeholder { get; set; }

    private string? Held =>
        _unanswered.Count > 0
            ? _unanswered.Last()
            : _seen;

    protected override void OnParametersSet()
    {
        var value = NullIfEmpty(Value);
        if (value == _seen) return;

        _seen = value;
        if (TryAnswer(value)) return;

        _pause?.Cancel();
        _unanswered.Clear();
        _text = value;
    }

    // The answered value goes, and with it the ones before, which it overtook
    private bool TryAnswer(string? value)
    {
        if (!_unanswered.Contains(value)) return false;

        while (_unanswered.Dequeue() != value)
        {
        }

        return true;
    }

    private async Task TypeAsync(string? text)
    {
        _text = text;
        if (!await PausedAsync()) return;

        var value = NullIfEmpty(text);
        if (value == Held) return;

        _unanswered.Enqueue(value);
        await ValueChanged.InvokeAsync(value);
    }

    // False once something newer, a key or a value from outside, took the text's place
    private async Task<bool> PausedAsync()
    {
        _pause?.Cancel();
        _pause?.Dispose();
        var pause = _pause = new CancellationTokenSource();
        var token = pause.Token;

        const ConfigureAwaitOptions Quietly =
            ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext;
        await Task.Delay(TypingPause, Time, token).ConfigureAwait(Quietly);

        return !token.IsCancellationRequested;
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrEmpty(value)
            ? null
            : value;

    public void Dispose()
    {
        _pause?.Cancel();
        _pause?.Dispose();
    }
}
