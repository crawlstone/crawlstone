using Microsoft.AspNetCore.Components;

namespace Flint.Components.Ui.Forms;

/// <summary>
/// The search field of a list filtered by what its URL or query holds. It hands the text on once the typing pauses or
/// the field is left, so whatever is pressed next comes after it. A value coming back to it never overwrites newer
/// typing, nor does a clear pressed before it; any other new value, as a link sets it, shows.
/// Further attributes land on the input.
/// </summary>
public partial class FilterInput
{
    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(300);

    // What was handed on and has not come back as Value, oldest first
    private readonly Queue<string?> _unanswered = [];

    private CancellationTokenSource? _pause;

    // Until the typing paused, and after the last key only
    private bool _typing;

    private string? _text;

    private string? _seen;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    /// <summary>What the list is filtered by; null and empty are the same.</summary>
    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    /// <summary>
    /// Filters by the text in place of <see cref="ValueChanged"/>, and says false when that was given up: the field
    /// then shows its value again.
    /// </summary>
    [Parameter]
    public Func<string?, Task<bool>>? Filter { get; set; }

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

        // Leaving the field hands its text on, so a clear pressed before this typing is only arriving now
        if (value is null && (_typing || _unanswered.Count > 0)) return;

        StopPause();
        _unanswered.Clear();

        // Already emptied by the press on a clear (js/filters.js), it isn't written: a letter may be on its way
        if (NullIfEmpty(_text) != value) _text = value;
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
        if (await PausedAsync()) await HandOnAsync();
    }

    private async Task LeaveAsync()
    {
        if (!_typing) return;

        StopPause();
        await HandOnAsync();
    }

    private async Task HandOnAsync()
    {
        var value = NullIfEmpty(_text);
        if (value == Held) return;

        _unanswered.Enqueue(value);
        if (Filter is null) await ValueChanged.InvokeAsync(value);
        else if (!await Filter(value)) GiveUp(value);
    }

    // Else the same text typed again would count as on its way still. Newer typing stays
    private void GiveUp(string? value)
    {
        if (!TryAnswer(value) || _typing || _unanswered.Count > 0) return;

        _text = _seen;
        StateHasChanged();
    }

    // False once something newer, a key or a value from outside, took the text's place
    private async Task<bool> PausedAsync()
    {
        StopPause();
        _typing = true;
        var pause = _pause = new CancellationTokenSource();
        var token = pause.Token;

        const ConfigureAwaitOptions Quietly =
            ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext;
        await Task.Delay(TypingPause, Time, token).ConfigureAwait(Quietly);

        if (token.IsCancellationRequested) return false;

        _typing = false;
        return true;
    }

    private void StopPause()
    {
        _typing = false;
        _pause?.Cancel();
        _pause?.Dispose();
        _pause = null;
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrEmpty(value)
            ? null
            : value;

    public void Dispose() => StopPause();
}
