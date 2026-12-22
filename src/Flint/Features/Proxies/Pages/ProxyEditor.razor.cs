using Flint.Components.Ui.Forms;
using Flint.Components.Ui.Overlays;
using Flint.Components.Ui.Primitives;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Flint.Features.Proxies.Pages;

/// <summary>
/// The sheet that adds a proxy or changes one. It never holds the password the proxy has. What somebody else changed
/// meanwhile is shown, and only a press after that saves over it.
/// </summary>
public sealed partial class ProxyEditor : IDisposable
{
    private static readonly IReadOnlyList<ProxyScheme> Schemes = Enum.GetValues<ProxyScheme>();

    private readonly CancellationTokenSource _left = new();

    private IReadOnlyDictionary<string, string[]> _problems = new Dictionary<string, string[]>();

    private bool _wasOpen;

    private bool _wasRemoved;

    private bool _foundRemoved;

    // Focus goes there once the next render shows it
    private bool _focusNotice;

    private bool _focusProblem;

    private ElementReference _notice;

    private Input _hostInput = null!;

    private Input _portInput = null!;

    private Input _userInput = null!;

    private Input _passwordInput = null!;

    private Input _countryInput = null!;

    private Input _labelInput = null!;

    private Textarea _noteInput = null!;

    private bool _saving;

    // Saved or left, what is still on its way from the browser or the server changes nothing in the sheet
    private bool _saved;

    private int _opened;

    // The proxy the fields rest on, none for a new one
    private ProxyEndpoint? _base;

    // The one they rested on before the last change by somebody else
    private ProxyEndpoint? _before;

    // As the list had it last
    private ProxyEndpoint? _listed;

    // As somebody made it since then, not taken into the fields yet
    private ProxyEndpoint? _news;

    // The browser has shown the last change for certain
    private bool _isShown;

    // The Save button's click was the second or later of a double click
    private bool _repeatedSave;

    private string? _failure;

    private ProxyFields _fields = new();

    [Parameter]
    public bool Open { get; set; }

    /// <summary>The proxy to change, or none to add one.</summary>
    [Parameter]
    public ProxyState? Proxy { get; set; }

    /// <summary>The proxy was removed while the sheet shows it.</summary>
    [Parameter]
    public bool IsRemoved { get; set; }

    [Parameter]
    public bool IsTesting { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public EventCallback OnSaved { get; set; }

    [Parameter]
    public EventCallback<ProxyState> OnTest { get; set; }

    [Inject]
    private IProxyAdministration Proxies { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState> Authentication { get; set; } = null!;

    [Inject]
    private ToastService Toasts { get; set; } = null!;

    [Inject]
    private ILogger<ProxyEditor> Logger { get; set; } = null!;

    private string? PasswordHint =>
        Proxy?.Proxy.PasswordProtected is null
            ? null
            : "Leave empty to keep the password. A new host, port, user or type needs it again.";

    private bool IsGone => IsRemoved || _foundRemoved;

    private bool IsWarned => _before is not null && _news is null;

    // What somebody else changed; while a save is under way it may be the save's own
    private IReadOnlyList<string> Changes =>
        (_saving || _saved || IsGone, _before, _news) switch
        {
            (true, _, _) or (_, null, null) => [],
            (_, _, { } news) => ProxyWords.ChangesOf(_base!, news),
            (_, { } before, _) => ProxyWords.ChangesOf(before, _base!)
        };

    private string SaveLabel =>
        this switch
        {
            { Proxy: null } => "Add proxy",
            { IsWarned: true } => "Save over it",
            _ => "Save"
        };

    private string? Notice =>
        IsGone
            ? "This proxy was removed, so it can't be tested or saved."
            : _failure;

    // In the order of the form
    private IReadOnlyList<(string Field, Func<ValueTask> Focus)> Fields =>
    [
        ("host", _hostInput.FocusAsync),
        ("port", _portInput.FocusAsync),
        ("user", _userInput.FocusAsync),
        ("password", _passwordInput.FocusAsync),
        ("country", _countryInput.FocusAsync),
        ("label", _labelInput.FocusAsync),
        ("note", _noteInput.FocusAsync)
    ];

    // Filled as it opens, so a change that comes while it is open keeps what was typed
    protected override void OnParametersSet()
    {
        if (Open && (!_wasOpen || Proxy?.Proxy.Id != _base?.Id)) Fill(Proxy?.Proxy);
        else if (Open && IsRemoved && !_wasRemoved) _focusNotice = true;

        if (Proxy?.Proxy is { } listed && _listed?.HasFieldsOf(listed) is false) Hear(listed);
        _listed = Proxy?.Proxy;
        _wasOpen = Open;
        _wasRemoved = IsRemoved;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // A field of a closed sheet is gone, and focusing it would end the circuit
        if (!Open) return;

        if (_focusNotice)
        {
            _focusNotice = false;
            var warnedOf = _base;
            if (await FocusNoticeAsync() && warnedOf == _base) _isShown = true;
        }

        if (_focusProblem)
        {
            _focusProblem = false;
            await FocusFirstProblemAsync();
        }
    }

    // Both sides keep their order, so with the browser's answer the notice is on screen and every earlier click is here
    private async Task<bool> FocusNoticeAsync()
    {
        if (_notice.Context is null) return false;

        try
        {
            await _notice.FocusAsync();
            return true;
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException or TaskCanceledException)
        {
            return false;
        }
    }

    private void Fill(ProxyEndpoint? proxy)
    {
        _fields = ProxyFields.Of(proxy);
        _problems = new Dictionary<string, string[]>();
        _failure = null;
        _base = proxy;
        _listed = proxy;
        _news = null;
        _before = null;
        _isShown = false;
        _foundRemoved = false;
        _saving = false;
        _saved = false;
        _opened++;
    }

    private string? ProblemOf(string field) => _problems.GetValueOrDefault(field)?.FirstOrDefault();

    private async Task FocusFirstProblemAsync()
    {
        var wrong = Fields.FirstOrDefault(field => _problems.ContainsKey(field.Field));
        if (wrong.Focus is { } focus) await focus();
    }

    private async Task SaveAsync()
    {
        // A second click would save over a change nobody has seen
        if (!Open || _saving || _saved || _repeatedSave || IsGone) return;

        if (_news is not null || (IsWarned && !_isShown))
        {
            Warn();
            return;
        }

        var sheet = _opened;
        var seen = _base;

        _saving = true;
        _problems = new Dictionary<string, string[]>();
        _failure = null;

        try
        {
            var authentication = await Authentication;
            var by = authentication.User.Caller;

            var changed = await SendAsync(seen, by);
            if (changed is not null)
            {
                // The list first: the notice shows once the save has ended, and the focus goes there with it
                if (IsStill(sheet)) Hear(changed);
                await OnSaved.InvokeAsync();
                if (!IsStill(sheet))
                {
                    TellNotSaved(seen, "Somebody else changed it meanwhile.");
                    return;
                }

                Warn();
                return;
            }

            if (IsStill(sheet))
            {
                _saved = true;
                _fields.Password = null;
                await OnClose.InvokeAsync();
            }

            await OnSaved.InvokeAsync();
        }
        catch (FlintException exception)
            when (IsStill(sheet) && exception.Error.Details is IReadOnlyDictionary<string, string[]> details)
        {
            _problems = details;
            _focusProblem = true;
        }
        catch (FlintException exception) when (exception.Error.Code is ErrorCode.NotFound)
        {
            if (IsStill(sheet))
            {
                _foundRemoved = true;
                _focusNotice = true;
            }
            else
            {
                TellNotSaved(seen, exception.Message);
            }

            await OnSaved.InvokeAsync();
        }
        catch (FlintException exception)
        {
            Tell(sheet, seen, exception.Message);
        }
        catch (Exception exception) when (!_left.IsCancellationRequested)
        {
            // The type alone: a message could quote what was entered, a password included
            Logger.LogWarning("The proxy wasn't saved: {Error}", exception.GetType().Name);
            Tell(sheet, seen, "Try again in a moment.");
        }
        finally
        {
            if (sheet == _opened) _saving = false;
        }
    }

    private async Task<ProxyEndpoint?> SendAsync(ProxyEndpoint? seen, Caller by)
    {
        if (seen is not null) return await Proxies.ChangeAsync(seen, _fields.Entered(), by, _left.Token);

        await Proxies.AddAsync(_fields.Entered(), by, _left.Token);
        return null;
    }

    // Taken back before anybody was warned, a change is none
    private void Hear(ProxyEndpoint now) => _news = now.HasFieldsOf(_base!) ? null : now;

    // The fields follow at the press and not with the news, since what was typed may still be on its way then
    private void Warn()
    {
        if (_news is { } news)
        {
            _fields.Follow(_base!, news);
            _before = _base;
            _base = news;
            _news = null;
            _isShown = false;
        }

        _failure = null;
        _focusNotice = true;
    }

    // In the sheet it was sent from, or in a toast once that is gone
    private void Tell(int sheet, ProxyEndpoint? sent, string reason)
    {
        if (!IsStill(sheet))
        {
            TellNotSaved(sent, reason);
            return;
        }

        _failure = $"The proxy wasn't saved. {reason}";
        _focusNotice = true;
    }

    private void TellNotSaved(ProxyEndpoint? sent, string reason)
    {
        var description = sent is null
            ? reason
            : $"{sent.Name}: {reason}";

        Toasts.Show("The proxy wasn't saved", description, Tone.Warning);
    }

    private bool IsStill(int sheet) => Open && sheet == _opened;

    // The second click of a double click comes after a quick test has ended
    private Task TestAsync(MouseEventArgs args, ProxyState tested) =>
        args.Detail > 1
            ? Task.CompletedTask
            : OnTest.InvokeAsync(tested);

    private async Task OnOpenChangedAsync(bool open)
    {
        if (!open) await CloseAsync();
    }

    private async Task CloseAsync()
    {
        _fields.Password = null;
        await OnClose.InvokeAsync();
    }

    public void Dispose()
    {
        _left.Cancel();
        _left.Dispose();
    }
}
