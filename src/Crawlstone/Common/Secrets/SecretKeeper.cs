using Microsoft.JSInterop;

namespace Crawlstone.Common.Secrets;

/// <summary>
/// Keeps a secret that is shown once from getting lost, from its making until it was stored.
/// Whoever makes the secret holds one keeper for it and hands it to <c>SecretDialog</c> and <c>SecretLock</c>.
/// The secret stands in <see cref="Secret"/> alone: never log it or put it in a message.
/// </summary>
// Over a slow line clicks arrive meant for an older screen, so every rule is checked here, not by a disabled button
public sealed class SecretKeeper(IJSRuntime js)
{
    private readonly BrowserEcho _browser = new(js);

    private bool _isPutAway;

    private bool _isGone;

    // The browser has shown for certain that the secret on screen is dead
    private bool _isReplacementSeen;

    /// <summary>
    /// Raised after each change of the keeper's state.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    /// The secret from its making until its dialog has closed, otherwise <c>null</c>.
    /// </summary>
    public string? Secret { get; private set; }

    /// <summary>
    /// Whether a change runs whose outcome is still to be told.
    /// </summary>
    public bool IsUnderWay { get; private set; }

    /// <summary>
    /// Whether a copy was tried, successful or not.
    /// </summary>
    public bool IsCopyTried { get; private set; }

    /// <summary>
    /// Whether somebody tried to leave the secret and has not tried a copy since.
    /// </summary>
    public bool IsHeldBack { get; private set; }

    /// <summary>
    /// Whether somebody else ended the secret while it was on screen, so nothing is lost with it.
    /// </summary>
    public bool IsReplaced { get; private set; }

    /// <summary>
    /// Whether the secret is on screen and was not put away yet.
    /// </summary>
    public bool IsShowing => Secret is not null && !_isPutAway;

    /// <summary>
    /// Whether leaving now would lose a secret or the outcome of a change.
    /// </summary>
    public bool MustStay => IsUnderWay || MustBeStored;

    /// <summary>
    /// Whether the secret on screen still counts, as far as the person can know.
    /// </summary>
    public bool MustBeStored => IsShowing && !_isReplacementSeen;

    /// <summary>
    /// Runs the change, unless another one runs or a secret is on screen, which it could replace.
    /// </summary>
    public async Task RunAsync(Func<Task> change)
    {
        if (_isGone || IsUnderWay || IsShowing) return;

        IsUnderWay = true;
        Tell();

        try
        {
            await change();
        }
        finally
        {
            IsUnderWay = false;
            Tell();
        }
    }

    /// <summary>
    /// Makes the secret with <paramref name="make"/> and shows it; <c>null</c> from it is a refusal.
    /// Returns <c>false</c> when the browser didn't answer, so nothing was made that nobody would have seen.
    /// </summary>
    public async Task<bool> MakeAsync(Func<Task<string?>> make)
    {
        var isAnswered = true;

        await RunAsync(async () =>
        {
            isAnswered = await _browser.AnswersAsync();
            if (!isAnswered || _isGone) return;

            var secret = await make();
            Show(secret);
        });

        return isAnswered;
    }

    /// <summary>
    /// Takes note of a copy by the button, whether it worked or not, or by hand.
    /// </summary>
    public void CopyTried()
    {
        IsCopyTried = true;
        IsHeldBack = false;
        Tell();
    }

    /// <summary>
    /// Stops the keeper for a page that is gone, so a click still on its way makes nothing.
    /// </summary>
    public void Leave() => _isGone = true;

    /// <summary>
    /// Tells whoever tries to leave to store the secret first.
    /// </summary>
    public void HoldBack()
    {
        IsHeldBack = MustBeStored;
        Tell();
    }

    /// <summary>
    /// Notes whether somebody else has ended the secret on screen.
    /// </summary>
    public void Replaced(bool isReplaced)
    {
        if (isReplaced == IsReplaced) return;

        IsReplaced = isReplaced;
        _isReplacementSeen = false;
        Tell();
    }

    /// <summary>
    /// Notes that the browser has shown for certain that the secret is dead.
    /// </summary>
    public void ReplacementShown()
    {
        if (!IsShowing || !IsReplaced || _isReplacementSeen) return;

        _isReplacementSeen = true;
        Tell();
    }

    /// <summary>
    /// Puts away a secret that was copied, or that was replaced and is known to be.
    /// </summary>
    public void PutAway()
    {
        // A click from before the replacement showed would put the secret away unnoticed
        var mayGo = IsReplaced
            ? _isReplacementSeen
            : IsCopyTried;

        if (!IsShowing || !mayGo) return;

        _isPutAway = true;
        Tell();
    }

    /// <summary>
    /// Lets go of a secret that was put away, once the browser shows it no more.
    /// </summary>
    public void Forget()
    {
        if (IsShowing) return;

        Secret = null;
        Tell();
    }

    private void Show(string? secret)
    {
        Secret = secret;
        IsReplaced = false;
        IsHeldBack = false;
        IsCopyTried = false;
        _isPutAway = false;
        _isReplacementSeen = false;
    }

    private void Tell() => Changed?.Invoke();
}
