using System.Globalization;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Errors;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace Flint.Features.Proxies.Pages;

/// <summary>The sheet that adds a proxy or changes one. It never holds the password the proxy has.</summary>
public sealed partial class ProxyEditor : IDisposable
{
    private static readonly IReadOnlyList<ProxyScheme> Schemes = Enum.GetValues<ProxyScheme>();

    private readonly CancellationTokenSource _left = new();

    private IReadOnlyDictionary<string, string[]> _problems = new Dictionary<string, string[]>();

    private bool _wasOpen;

    private bool _saving;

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

    // Filled as it opens, so a change that comes while it is open keeps what was typed
    protected override void OnParametersSet()
    {
        if (Open && !_wasOpen) Fill(Proxy?.Proxy);
        _wasOpen = Open;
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
    }

    private string? ProblemOf(string field) => _problems.GetValueOrDefault(field)?.FirstOrDefault();

    private async Task SaveAsync()
    {
        if (_saving) return;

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

            _password = null;
            await OnClose.InvokeAsync();
            await OnSaved.InvokeAsync();
        }
        catch (FlintException exception) when (exception.Error.Details is IReadOnlyDictionary<string, string[]> details)
        {
            _problems = details;
        }
        catch (FlintException exception)
        {
            _failure = exception.Message;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _failure = "The proxy wasn't saved. Try again in a moment.";
        }
        finally
        {
            _saving = false;
        }
    }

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
        if (open) return;

        _password = null;
        await OnClose.InvokeAsync();
    }

    public void Dispose()
    {
        _left.Cancel();
        _left.Dispose();
    }
}
