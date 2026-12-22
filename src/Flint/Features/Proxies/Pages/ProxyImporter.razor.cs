using Flint.Components.Ui.Overlays;
using Flint.Components.Ui.Primitives;
using Flint.Features.Proxies.Importing;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Errors;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace Flint.Features.Proxies.Pages;

/// <summary>The sheet that reads a pasted list, shows what an import would do, and imports it.</summary>
public sealed partial class ProxyImporter : IAsyncDisposable
{
    private const int Listed = 5;

    // A list can be wrong in thousands of lines, and the first of them say how
    private const int MostProblems = 100;

    // The longest list in UTF-8, at four bytes a letter
    private const long MostBytes = 4L * ProxyList.MaxLength;

    private static readonly IReadOnlyList<ProxyScheme> Schemes = Enum.GetValues<ProxyScheme>();

    private readonly CancellationTokenSource _left = new();

    private ProxyListReader? _reader;

    private ElementReference _list;

    private ElementReference _preview;

    private bool _isPreviewNew;

    private bool _isListBack;

    private ProxyList? _parsed;

    private ProxyImport? _import;

    private ProxyScheme _scheme;

    private string? _country;

    private string? _failure;

    private bool _busy;

    private bool _wasOpen;

    // A new textarea each time, so that no earlier list comes back with its passwords
    private int _opened;

    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public EventCallback OnImported { get; set; }

    [Inject]
    private IProxyAdministration Proxies { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState> Authentication { get; set; } = null!;

    [Inject]
    private ToastService Toasts { get; set; } = null!;

    [Inject]
    private ILogger<ProxyImporter> Logger { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    protected override void OnParametersSet()
    {
        if (Open && !_wasOpen) Reset();
        _wasOpen = Open;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // What a closed sheet showed is gone, and focusing it would end the circuit
        if (!Open) return;

        // Back leaves with the preview, so the focus it had goes to the list again
        if (_isListBack)
        {
            _isListBack = false;
            await _list.FocusIfRenderedAsync();
        }

        if (!_isPreviewNew || _import is null) return;

        _isPreviewNew = false;
        await _preview.FocusIfRenderedAsync();
    }

    private void Reset()
    {
        _opened++;
        _parsed = null;
        _import = null;
        _failure = null;
        _country = null;
        _scheme = ProxyScheme.Http;
    }

    private async Task PreviewAsync()
    {
        await RunAsync("The list couldn't be read. Try again in a moment.", async () =>
        {
            var text = await ReadListAsync();
            var country = string.IsNullOrWhiteSpace(_country) ? null : _country;

            // Thousands of lines, away from the circuit's thread
            var list = await Task.Run(() => ProxyList.Parse(text, _scheme, country), _left.Token);
            if (list.Lines.Count == 0 && list.Problems.Count == 0)
            {
                _failure = "Paste at least one line.";
                return;
            }

            _import = await Proxies.PreviewAsync(list, _left.Token);
            _parsed = list;
            _isPreviewNew = true;
        });
    }

    private async Task<string> ReadListAsync()
    {
        _reader ??= new ProxyListReader(JS);
        if (await _reader.ReadAsync(_list) is not { } stream)
            throw new InvalidOperationException("The browser gave no list.");

        await using (stream)
        {
            if (stream.Length > MostBytes) ProxyList.Parse(new string(' ', ProxyList.MaxLength + 1));

            await using var bytes = await stream.OpenReadStreamAsync(MostBytes, _left.Token);
            using var text = new StreamReader(bytes);

            return await text.ReadToEndAsync(_left.Token);
        }
    }

    private void Back()
    {
        _import = null;
        _isListBack = true;
    }

    private async Task ImportAsync()
    {
        if (!Open || _parsed is not { } list) return;

        var sheet = _opened;

        await RunAsync("Nothing was imported. Try again in a moment.", async () =>
        {
            var authentication = await Authentication;
            var import = await Proxies.ImportAsync(list, authentication.User.Caller, _left.Token);
            var isStill = Open && sheet == _opened;

            // A second click on its way finds no list to import
            if (isStill) _parsed = null;

            Toasts.Show($"{Counted(import.New.Count, "proxy", "proxies")} imported", tone: Tone.Success);
            if (isStill) await OnClose.InvokeAsync();
            await OnImported.InvokeAsync();
        });
    }

    private async Task RunAsync(string failure, Func<Task> run)
    {
        if (_busy) return;

        _busy = true;
        _failure = null;

        try
        {
            await run();
        }
        catch (FlintException exception)
        {
            _failure = exception.Message;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Without what was pasted, which holds passwords
            Logger.LogWarning("The list of proxies can't be handled: {Error}", exception.GetType().Name);
            _failure = failure;
        }
        finally
        {
            _busy = false;
        }
    }

    private static string Counted(int count, string one, string many) =>
        count == 1
            ? $"1 {one}"
            : $"{count:N0} {many}";

    private async Task OnOpenChangedAsync(bool open)
    {
        if (!open) await OnClose.InvokeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _left.CancelAsync();
        if (_reader is not null) await _reader.DisposeAsync();
        _left.Dispose();
    }
}
