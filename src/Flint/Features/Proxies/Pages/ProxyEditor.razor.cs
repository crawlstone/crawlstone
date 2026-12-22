using System.Globalization;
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

    // The proxy the form was filled from, none for a new one
    private ProxyEndpoint? _filledFrom;

    // As the list had it last
    private ProxyEndpoint? _listed;

    // As it became since the form was filled, if somebody changed it
    private ProxyEndpoint? _changed;

    // The change a press on Save was held back for, and the one the browser has shown for certain after that
    private ProxyEndpoint? _warnedOf;

    private ProxyEndpoint? _shown;

    // The Save button's click was the second or later of a double click
    private bool _repeatedSave;

    private string? _failure;

    private ProxyScheme _scheme;

    private string? _host;

    private string? _port;

    private string? _user;

    private string? _password;

    private string? _country;

    private string? _label;

    private string? _note;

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

    // What somebody else made of the proxy; while a save is under way it may be the save's own
    private ProxyEndpoint? Theirs =>
        _saving || _saved || IsGone || _filledFrom is null || _changed?.HasFieldsOf(_filledFrom) is not false
            ? null
            : _changed;

    private bool IsWarned => Theirs is { } theirs && _warnedOf?.HasFieldsOf(theirs) is true;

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
        if (Open && !_wasOpen) Fill(Proxy?.Proxy);
        else if (Open && IsRemoved && !_wasRemoved) _focusNotice = true;

        if (Proxy?.Proxy is { } listed && _listed?.HasFieldsOf(listed) is false) _changed = listed;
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
            var warnedOf = _warnedOf;
            if (await FocusNoticeAsync()) _shown = warnedOf;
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
        _scheme = proxy?.Scheme ?? ProxyScheme.Http;
        _host = proxy?.Host;
        _port = proxy?.Port.ToString(CultureInfo.InvariantCulture);
        _user = proxy?.User;
        _password = null;
        _country = proxy?.Country;
        _label = proxy?.Label;
        _note = proxy?.Note;
        _problems = new Dictionary<string, string[]>();
        _failure = null;
        _filledFrom = proxy;
        _listed = proxy;
        _changed = null;
        _warnedOf = null;
        _shown = null;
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

        var theirs = Theirs;
        if (theirs is not null && _shown?.HasFieldsOf(theirs) is not true)
        {
            WarnOf(theirs);
            return;
        }

        var sheet = _opened;
        var seen = theirs ?? _filledFrom;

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
                await OnSaved.InvokeAsync();
                if (IsStill(sheet)) WarnOf(changed);
                else TellNotSaved("Somebody else changed it meanwhile.");

                return;
            }

            if (IsStill(sheet))
            {
                _saved = true;
                _password = null;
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
                TellNotSaved(exception.Message);
            }

            await OnSaved.InvokeAsync();
        }
        catch (FlintException exception)
        {
            Tell(sheet, exception.Message);
        }
        catch (Exception exception) when (!_left.IsCancellationRequested)
        {
            // The type alone: a message could quote what was entered, a password included
            Logger.LogWarning("The proxy wasn't saved: {Error}", exception.GetType().Name);
            Tell(sheet, "Try again in a moment.");
        }
        finally
        {
            if (sheet == _opened) _saving = false;
        }
    }

    private async Task<ProxyEndpoint?> SendAsync(ProxyEndpoint? seen, Caller by)
    {
        var entered = Entered();

        if (seen is null)
        {
            await Proxies.AddAsync(entered, by, _left.Token);
            return null;
        }

        var filledFrom = _filledFrom!;
        var changed = await Proxies.ChangeAsync(seen, entered, by, _left.Token);

        // Taken back meanwhile, it is what the form was filled from, which everybody here has seen
        return changed?.HasFieldsOf(filledFrom) is true
            ? await Proxies.ChangeAsync(changed, entered, by, _left.Token)
            : changed;
    }

    // Nothing is sent before the notice was on screen; its focus says when
    private void WarnOf(ProxyEndpoint theirs)
    {
        _changed = theirs;
        _warnedOf = theirs;
        _failure = null;
        _focusNotice = true;
    }

    // In the sheet it was sent from, or in a toast once that is gone
    private void Tell(int sheet, string reason)
    {
        if (!IsStill(sheet))
        {
            TellNotSaved(reason);
            return;
        }

        _failure = $"The proxy wasn't saved. {reason}";
        _focusNotice = true;
    }

    private void TellNotSaved(string reason) => Toasts.Show("The proxy wasn't saved", reason, Tone.Warning);

    private bool IsStill(int sheet) => Open && sheet == _opened;

    // The second click of a double click comes after a quick test has ended
    private Task TestAsync(MouseEventArgs args, ProxyState tested) =>
        args.Detail > 1
            ? Task.CompletedTask
            : OnTest.InvokeAsync(tested);

    // What is no number is out of range for the rules, which say what a port is
    private ProxyDetails Entered() =>
        new(_scheme, _host ?? "", int.TryParse(_port, NumberStyles.Integer, CultureInfo.InvariantCulture, out var port)
            ? port
            : 0)
        {
            User = _user,
            Password = _password,
            Country = _country,
            Label = _label,
            Note = _note
        };

    private async Task OnOpenChangedAsync(bool open)
    {
        if (!open) await CloseAsync();
    }

    private async Task CloseAsync()
    {
        _password = null;
        await OnClose.InvokeAsync();
    }

    public void Dispose()
    {
        _left.Cancel();
        _left.Dispose();
    }
}
