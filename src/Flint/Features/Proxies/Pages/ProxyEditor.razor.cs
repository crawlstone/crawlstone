using System.Globalization;
using Flint.Components.Ui.Forms;
using Flint.Components.Ui.Primitives;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Errors;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;

namespace Flint.Features.Proxies.Pages;

/// <summary>The sheet that adds a proxy or changes one. It never holds the password the proxy has.</summary>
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

    private string? PasswordHint =>
        Proxy?.Proxy.PasswordProtected is null
            ? null
            : "Leave empty to keep the password. A new host, port, user or type needs it again.";

    private bool IsGone => IsRemoved || _foundRemoved;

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
            await _notice.FocusIfRenderedAsync();
        }

        if (_focusProblem)
        {
            _focusProblem = false;
            await FocusFirstProblemAsync();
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
        _foundRemoved = false;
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
        if (!Open || _saving || _saved || IsGone) return;

        var sheet = _opened;

        _saving = true;
        _problems = new Dictionary<string, string[]>();
        _failure = null;

        try
        {
            var authentication = await Authentication;
            var by = authentication.User.Caller;

            if (Proxy is { } known)
                await Proxies.ChangeAsync(known.Proxy.Id, Entered(), by, _left.Token);
            else
                await Proxies.AddAsync(Entered(), by, _left.Token);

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

            await OnSaved.InvokeAsync();
        }
        catch (FlintException exception) when (IsStill(sheet))
        {
            _failure = exception.Message;
            _focusNotice = true;
        }
        catch (Exception exception) when (IsStill(sheet) && exception is not OperationCanceledException)
        {
            _failure = "The proxy wasn't saved. Try again in a moment.";
            _focusNotice = true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The sheet it was sent from is gone, so there is nowhere to say it
        }
        finally
        {
            _saving = false;
        }
    }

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
