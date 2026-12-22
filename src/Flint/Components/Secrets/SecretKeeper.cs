using Microsoft.JSInterop;

namespace Flint.Components.Secrets;

/// <summary>
/// Keeps a secret that is shown once from getting lost, from the moment it is made until it was stored. Over a slow
/// line clicks arrive that were meant for what the browser showed before, so every rule is checked here, never by a
/// disabled button alone. Whoever makes the secret holds one keeper for it and hands it to <see cref="SecretDialog"/>
/// and <see cref="SecretLock"/>. The secret stands in <see cref="Secret"/> alone: never log it or put it in a message.
/// </summary>
public sealed class SecretKeeper(IJSRuntime js)
{
    private readonly BrowserEcho _browser = new(js);

    private bool _isPutAway;

    // The browser has shown for certain that the secret on screen is dead
    private bool _isReplacementSeen;

    private bool _asksBrowser;

    /// <summary>Raised after each change of what the keeper tells.</summary>
    public event Action? Changed;

    /// <summary>The secret from its making until its dialog has closed.</summary>
    public string? Secret { get; private set; }

    /// <summary>While a change runs, whose outcome is still to be told.</summary>
    public bool IsUnderWay { get; private set; }

    /// <summary>Set once a copy was tried, whether it worked or not.</summary>
    public bool IsCopyTried { get; private set; }

    /// <summary>Set once somebody tried to leave the secret, until they tried a copy.</summary>
    public bool IsHeldBack { get; private set; }

    /// <summary>Somebody else ended the secret while it was on screen, so nothing is lost with it.</summary>
    public bool IsReplaced { get; private set; }

    /// <summary>The secret is on screen and was not put away yet.</summary>
    public bool IsShowing => Secret is not null && !_isPutAway;

    /// <summary>Leaving now would lose a secret, or what became of a change.</summary>
    public bool MustStay => IsUnderWay || MustBeStored;

    /// <summary>The secret on screen still counts, as far as the person can know.</summary>
    public bool MustBeStored => IsShowing && !_isReplacementSeen;

    /// <summary>Runs one change at a time and none beside a secret on screen, which it could replace.</summary>
    public async Task RunAsync(Func<Task> change)
    {
        if (IsUnderWay || IsShowing) return;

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
    /// Makes the secret and shows it, unless <paramref name="make"/> returns null for a refusal. False when the
    /// browser didn't answer, so nothing was made that nobody would have seen.
    /// </summary>
    public async Task<bool> MakeAsync(Func<Task<string?>> make)
    {
        var isAnswered = true;

        await RunAsync(async () =>
        {
            isAnswered = await _browser.AnswersAsync();
            if (!isAnswered) return;

            var secret = await make();
            Show(secret);
        });

        return isAnswered;
    }

    /// <summary>Takes note of a copy by the button, whether it worked or not, or by hand.</summary>
    public void CopyTried()
    {
        IsCopyTried = true;
        IsHeldBack = false;
        Tell();
    }

    /// <summary>Tells whoever tries to leave what to do with the secret first.</summary>
    public void HoldBack()
    {
        IsHeldBack = MustBeStored;
        Tell();
    }

    /// <summary>Says whether somebody else has ended the secret on screen.</summary>
    public void Replaced(bool isReplaced)
    {
        if (isReplaced == IsReplaced) return;

        IsReplaced = isReplaced;
        _isReplacementSeen = false;
        Tell();
    }

    /// <summary>
    /// After the render that says so: asks the browser until it has shown that the secret is dead, since a click from
    /// before would put it away unnoticed.
    /// </summary>
    public async Task ConfirmReplacedAsync()
    {
        if (!IsShowing || !IsReplaced || _isReplacementSeen || _asksBrowser) return;

        _asksBrowser = true;
        var isAnswered = await _browser.AnswersAsync();
        _asksBrowser = false;
        if (!isAnswered || !IsReplaced) return;

        _isReplacementSeen = true;
        Tell();
    }

    /// <summary>Puts a secret away that was copied, or that was replaced and is known to be.</summary>
    public void PutAway()
    {
        var mayGo = IsReplaced
            ? _isReplacementSeen
            : IsCopyTried;

        if (!IsShowing || !mayGo) return;

        _isPutAway = true;
        Tell();
    }

    /// <summary>Lets go of a secret that was put away, once the browser shows it no more.</summary>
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
