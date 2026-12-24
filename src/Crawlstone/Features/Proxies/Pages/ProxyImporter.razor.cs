using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Proxies.Importing;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Ui.Overlays.Toasts;
using Crawlstone.Ui.Primitives;
using Crawlstone.Ui.Primitives.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Proxies.Pages;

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

    // Ends with the sheet, so a preview still under way never reaches the next one
    private CancellationTokenSource _previewing = new();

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
        else if (!Open && _wasOpen) _previewing.Cancel();

        _wasOpen = Open;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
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
        _previewing.Dispose();
        _previewing = new CancellationTokenSource();
        _parsed = null;
        _import = null;
        _busy = false;
        _failure = null;
        _country = null;
        _scheme = ProxyScheme.Http;
    }

    // Once the browser shows the sheet no more: until then it would show an emptied one
    private void LetGo()
    {
        if (Open) return;

        _parsed = null;
        _import = null;
    }

    private async Task PreviewAsync()
    {
        await RunAsync("The list couldn't be read", _previewing.Token, async token =>
        {
            var text = await ReadListAsync(token);
            var country = string.IsNullOrWhiteSpace(_country) ? null : _country;

            // Thousands of lines, away from the circuit's thread
            var list = await Task.Run(() => ProxyList.Parse(text, _scheme, country), token);
            token.ThrowIfCancellationRequested();
            if (list.Lines.Count == 0 && list.Problems.Count == 0)
            {
                _failure = "Paste at least one line.";
                return;
            }

            var import = await Proxies.PreviewAsync(list, token);
            token.ThrowIfCancellationRequested();
            _import = import;
            _parsed = list;
            _isPreviewNew = true;
        });
    }

    private async Task<string> ReadListAsync(CancellationToken token)
    {
        _reader ??= new ProxyListReader(JS);
        if (await _reader.ReadAsync(_list) is not { } stream)
            throw new InvalidOperationException("The browser gave no list.");

        await using (stream)
        {
            if (stream.Length > MostBytes) ProxyList.Parse(new string(' ', ProxyList.MaxLength + 1));

            await using var bytes = await stream.OpenReadStreamAsync(MostBytes, token);
            using var text = new StreamReader(bytes);

            return await text.ReadToEndAsync(token);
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

        await RunAsync("The proxies weren't imported", _left.Token, async token =>
        {
            var authentication = await Authentication;
            var import = await Proxies.ImportAsync(list, authentication.User.Caller, token);
            var isStill = IsStill(sheet);

            // A second click on its way finds no list to import
            if (isStill) _parsed = null;

            Toasts.Show($"{Counted(import.New.Count, "proxy", "proxies")} imported", tone: Tone.Success);
            if (isStill) await OnClose.InvokeAsync();
            await OnImported.InvokeAsync();
        });
    }

    private async Task RunAsync(string failure, CancellationToken token, Func<CancellationToken, Task> run)
    {
        var sheet = _opened;
        _busy = true;
        _failure = null;

        try
        {
            await run(token);
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            // Nobody waits for a preview once its sheet is closed, or for anything once the page is left
        }
        catch (CrawlstoneException exception)
        {
            Tell(sheet, failure, exception.Message);
        }
        catch (Exception exception)
        {
            // Without what was pasted, which holds passwords
            Logger.LogWarning("The list of proxies can't be handled: {Error}", exception.GetType().Name);
            Tell(sheet, failure, "Try again in a moment.");
        }
        finally
        {
            if (sheet == _opened) _busy = false;
        }
    }

    // In the sheet it was sent from, or in a toast once that is gone
    private void Tell(int sheet, string failure, string reason)
    {
        if (IsStill(sheet)) _failure = $"{failure}. {reason}";
        else Toasts.Show(failure, reason, Tone.Warning);
    }

    private bool IsStill(int sheet) => Open && sheet == _opened;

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
        await _previewing.CancelAsync();
        await _left.CancelAsync();
        if (_reader is not null) await _reader.DisposeAsync();
        _previewing.Dispose();
        _left.Dispose();
    }
}
